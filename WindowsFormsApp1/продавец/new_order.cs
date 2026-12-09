using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Linq;
using System.Diagnostics;
using MySql.Data.MySqlClient;
using System.Collections.Generic;

namespace WindowsFormsApp1
{
    public partial class new_order : Form
    {
        private DataTable cartTable;
        private int selectedClientId = 0;
        private string selectedClientName = "Не выбран";
        private string selectedClientPhone = "-";

        // Для пагинации
        private int currentPage = 0;
        private const int PageSize = 3;
        private const string PlaceholderFile = "p1013.png";
        private int totalRows = 0;

        public new_order()
        {
            InitializeComponent();
        }

        private void new_order_Load(object sender, EventArgs e)
        {
            // === ДАТА ЗАКАЗА ТОЛЬКО СЕГОДНЯШНЯЯ ===
            DateTime today = DateTime.Today;

            dateTimePicker1.MinDate = today;
            dateTimePicker1.MaxDate = today;
            dateTimePicker1.Value = today;
            dateTimePicker1.Format = DateTimePickerFormat.Custom;
            dateTimePicker1.CustomFormat = "dd.MM.yyyy";
            dateTimePicker1.ShowUpDown = false;
            dateTimePicker1.Enabled = false;

            // Настройка таблиц
            dataGridViewProducts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridViewProducts.MultiSelect = false;
            dataGridViewProducts.ReadOnly = true;

            dataGridViewCart.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridViewCart.MultiSelect = false;
            dataGridViewCart.ReadOnly = true;

            InitCart();
            LoadProducts();
            GenerateOrderNumber();

            // Контекстное меню
            contextMenuStrip1.Items.Clear();
            contextMenuStrip1.Items.Add("Добавить в заказ", null, AddToCart_Click);
            dataGridViewProducts.ContextMenuStrip = contextMenuStrip1;

            ContextMenuStrip cartMenu = new ContextMenuStrip();
            cartMenu.Items.Add("Удалить из корзины", null, RemoveFromCart_Click);
            dataGridViewCart.ContextMenuStrip = cartMenu;

            labelClient.Text = "Не выбран";
            labelPhone.Text = "-";

            if (this.Tag != null && int.TryParse(this.Tag.ToString(), out int article))
                SelectProductInGrid(article);
        }

        // ===== КОРЗИНА =====
        private void InitCart()
        {
            cartTable = new DataTable();
            cartTable.Columns.Add("Article", typeof(int));
            cartTable.Columns.Add("Name", typeof(string));
            cartTable.Columns.Add("Price", typeof(decimal));
            cartTable.Columns.Add("Count", typeof(int));
            cartTable.Columns.Add("Sum", typeof(decimal));

            dataGridViewCart.DataSource = cartTable;
            dataGridViewCart.Columns["Article"].Visible = false;
            dataGridViewCart.Columns["Name"].HeaderText = "Товар";
            dataGridViewCart.Columns["Price"].HeaderText = "Цена";
            dataGridViewCart.Columns["Count"].HeaderText = "Кол-во";
            dataGridViewCart.Columns["Sum"].HeaderText = "Сумма";

            if (!dataGridViewCart.Columns.Contains("PlusButton"))
            {
                DataGridViewButtonColumn btnCol = new DataGridViewButtonColumn();
                btnCol.Name = "PlusButton";
                btnCol.HeaderText = "+";
                btnCol.Text = "+";
                btnCol.UseColumnTextForButtonValue = true;
                btnCol.Width = 30;
                btnCol.FlatStyle = FlatStyle.Flat;
                btnCol.DefaultCellStyle.BackColor = Color.LightGreen;
                dataGridViewCart.Columns.Add(btnCol);
                btnCol.DisplayIndex = dataGridViewCart.Columns.Count - 1;
            }

            UpdateTotalSum();
        }

        // ===== ЗАГРУЗКА ТОВАРОВ (МАКЕТ) =====
        private void LoadProducts()
        {
            string baseSql = @"
                FROM Products p
                WHERE p.count > 0";

            // 1. Считаем общее количество
            string countSql = "SELECT COUNT(*) " + baseSql;
            totalRows = Convert.ToInt32(Db.Query(countSql).Rows[0][0]);

            // 2. Данные с LIMIT и OFFSET
            string dataSql = "SELECT p.article, p.name_product, p.descriptions, p.count, p.price, p.photo "
                             + baseSql + " ORDER BY p.name_product"
                             + $" LIMIT {PageSize} OFFSET {currentPage * PageSize}";

            try
            {
                DataTable dt = Db.Query(dataSql);

                // Создаём таблицу для вывода
                DataTable resultTable = new DataTable();
                resultTable.Columns.Add("Article", typeof(int));
                resultTable.Columns.Add("Фото", typeof(Image));
                resultTable.Columns.Add("Информация", typeof(string));
                resultTable.Columns.Add("Скидка", typeof(string));

                foreach (DataRow row in dt.Rows)
                {
                    int article = Convert.ToInt32(row["article"]);
                    string name = row["name_product"].ToString();
                    string desc = row["descriptions"].ToString();
                    int count = Convert.ToInt32(row["count"]);
                    decimal price = Convert.ToDecimal(row["price"]);
                    string photoFile = row["photo"]?.ToString() ?? "";

                    Image img = LoadImage(photoFile);
                    string info = $"{name}\nОписание: {desc}\nЦена: {price:N2} руб.\nВ наличии: {count} шт.";
                    int discount = CalculateDiscount(count);
                    string discountText = discount > 0 ? $"-{discount}%" : "Без скидки";

                    resultTable.Rows.Add(article, img, info, discountText);
                }

                dataGridViewProducts.DataSource = resultTable;

                // Настройка колонок
                dataGridViewProducts.Columns["Article"].Visible = false;
                dataGridViewProducts.Columns["Фото"].Width = 120;
                dataGridViewProducts.Columns["Фото"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                ((DataGridViewImageColumn)dataGridViewProducts.Columns["Фото"]).ImageLayout = DataGridViewImageCellLayout.Zoom;

                dataGridViewProducts.Columns["Информация"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dataGridViewProducts.Columns["Информация"].DefaultCellStyle.Font = new Font("Arial", 10F);
                dataGridViewProducts.Columns["Информация"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;

                dataGridViewProducts.Columns["Скидка"].Width = 120;
                dataGridViewProducts.Columns["Скидка"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

                dataGridViewProducts.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                dataGridViewProducts.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
                dataGridViewProducts.RowTemplate.Height = 120;

                foreach (DataGridViewRow row in dataGridViewProducts.Rows)
                {
                    row.Height = 120;
                }

                Pagination();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message);
            }
        }

        // ===== ПАГИНАЦИЯ =====
        void Pagination()
        {
            for (int j = 0, count = this.Controls.Count; j < count; ++j)
            {
                this.Controls.RemoveByKey("page" + j);
            }

            int size = totalRows / PageSize;
            if (totalRows % PageSize != 0) size += 1;

            if (size == 0) return;

            List<int> pagesToShow = new List<int>();
            if (size <= 4)
            {
                for (int i = 1; i <= size; i++) pagesToShow.Add(i);
            }
            else
            {
                pagesToShow.Add(1);
                pagesToShow.Add(2);
                pagesToShow.Add(3);
                if (currentPage + 1 > 3 && currentPage + 1 < size)
                    pagesToShow.Add(currentPage + 1);
                pagesToShow.Add(size);
            }

            pagesToShow = pagesToShow.Distinct().OrderBy(x => x).ToList();
            int posX = dataGridViewProducts.Left;
            int posY = dataGridViewProducts.Bottom + 10;
            int step = 30;

            for (int i = 0; i < pagesToShow.Count; i++)
            {
                if (i > 0 && pagesToShow[i] - pagesToShow[i - 1] > 1)
                {
                    Label dots = new Label();
                    dots.Text = "...";
                    dots.AutoSize = true;
                    dots.Font = new Font("Microsoft Sans Serif", 10F, FontStyle.Bold);
                    dots.Location = new Point(posX, posY);
                    this.Controls.Add(dots);
                    posX += 25;
                }

                int pageNum = pagesToShow[i];
                LinkLabel ll = new LinkLabel();
                ll.Text = pageNum.ToString();
                ll.Name = "page" + pageNum;
                ll.AutoSize = true;
                ll.Font = new Font("Microsoft Sans Serif", 10F, FontStyle.Bold);
                ll.Location = new Point(posX, posY);
                ll.Tag = pageNum;
                ll.Click += new EventHandler(LinkLabel_Click);
                this.Controls.Add(ll);

                if (pageNum == currentPage + 1)
                {
                    ll.LinkBehavior = LinkBehavior.NeverUnderline;
                    ll.LinkColor = Color.Coral;
                }
                else
                {
                    ll.LinkBehavior = LinkBehavior.AlwaysUnderline;
                    ll.LinkColor = Color.Blue;
                }

                posX += step;
            }
        }

        private void LinkLabel_Click(object sender, EventArgs e)
        {
            LinkLabel l = sender as LinkLabel;
            if (l == null || l.Tag == null) return;

            int pageNum = Convert.ToInt32(l.Tag);

            foreach (var ctrl in this.Controls)
            {
                if (ctrl is LinkLabel link)
                {
                    link.LinkBehavior = LinkBehavior.AlwaysUnderline;
                    link.LinkColor = Color.Blue;
                }
            }

            currentPage = pageNum - 1;
            LoadProducts();
        }

        // ===== ДОБАВЛЕНИЕ В КОРЗИНУ =====
        private void AddToCart_Click(object sender, EventArgs e)
        {
            if (dataGridViewProducts.CurrentRow == null)
            {
                MessageBox.Show("Выберите товар в таблице!", "Ошибка");
                return;
            }

            var row = dataGridViewProducts.CurrentRow;

            if (row.Cells["Article"].Value == null || row.Cells["Article"].Value == DBNull.Value)
            {
                MessageBox.Show("Некорректные данные товара!", "Ошибка");
                return;
            }

            int article = Convert.ToInt32(row.Cells["Article"].Value);

            var dt = Db.Query("SELECT name_product, price, count FROM Products WHERE article = @a",
                new MySqlParameter("@a", article));

            if (dt.Rows.Count == 0) return;

            string name = dt.Rows[0]["name_product"].ToString();
            decimal price = Convert.ToDecimal(dt.Rows[0]["price"]);
            int stock = Convert.ToInt32(dt.Rows[0]["count"]);

            if (stock < 1)
            {
                MessageBox.Show("Товара нет в наличии!", "Внимание");
                return;
            }

            foreach (DataRow cartRow in cartTable.Rows)
            {
                if (Convert.ToInt32(cartRow["Article"]) == article)
                {
                    int currentCount = Convert.ToInt32(cartRow["Count"]);
                    if (currentCount + 1 > stock)
                    {
                        MessageBox.Show($"На складе осталось только {stock} шт.", "Внимание");
                        return;
                    }
                    cartRow["Count"] = currentCount + 1;
                    cartRow["Sum"] = (currentCount + 1) * price;
                    UpdateTotalSum();
                    return;
                }
            }

            cartTable.Rows.Add(article, name, price, 1, price);
            UpdateTotalSum();
        }

        // ===== УДАЛЕНИЕ ИЗ КОРЗИНЫ =====
        private void RemoveFromCart_Click(object sender, EventArgs e)
        {
            if (dataGridViewCart.CurrentRow == null) return;

            int index = dataGridViewCart.CurrentRow.Index;
            if (index >= 0 && index < cartTable.Rows.Count)
            {
                cartTable.Rows.RemoveAt(index);
                UpdateTotalSum();
            }
        }

        // ===== ПЛЮСИК В КОРЗИНЕ =====
        private void dataGridViewCart_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dataGridViewCart.Columns[e.ColumnIndex].Name == "PlusButton")
            {
                int article = Convert.ToInt32(dataGridViewCart.Rows[e.RowIndex].Cells["Article"].Value);

                try
                {
                    var dtStock = Db.Query("SELECT count FROM Products WHERE article=@a", new MySqlParameter("@a", article));

                    if (dtStock.Rows.Count == 0)
                    {
                        MessageBox.Show("Товар удален из базы!", "Ошибка");
                        cartTable.Rows.RemoveAt(e.RowIndex);
                        UpdateTotalSum();
                        return;
                    }

                    int stock = Convert.ToInt32(dtStock.Rows[0]["count"]);
                    DataRow cartRow = cartTable.Rows[e.RowIndex];
                    int currentCount = Convert.ToInt32(cartRow["Count"]);

                    if (currentCount + 1 <= stock)
                    {
                        cartRow["Count"] = currentCount + 1;
                        cartRow["Sum"] = (currentCount + 1) * Convert.ToDecimal(cartRow["Price"]);
                        UpdateTotalSum();
                    }
                    else
                    {
                        MessageBox.Show($"На складе осталось только {stock} шт. товара «{cartRow["Name"]}»!",
                            "Ограничение", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка обновления: " + ex.Message);
                }
            }
        }

        // ===== ПОДСЧЕТ СУММЫ (БЕЗ СКИДКИ ПО ПЯТНИЦАМ) =====
        private void UpdateTotalSum()
        {
            if (cartTable == null) return;

            decimal totalWithoutDiscount = 0;
            foreach (DataRow row in cartTable.Rows)
                totalWithoutDiscount += Convert.ToDecimal(row["Sum"]);

            // Скидка по пятницам УБРАНА. Выводим просто сумму.
            label7.Text = $"{totalWithoutDiscount:N2} руб.";
            label8.Text = "0,00 руб. (0%)"; // Скидка не применяется
            label4.Text = $"{totalWithoutDiscount:N2} руб.";
        }

        // ===== ЗАГРУЗКА КАРТИНКИ =====
        private Image LoadImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return LoadPlaceholder();

            string path = Path.Combine(Application.StartupPath, "Recuserse", fileName);
            if (!File.Exists(path))
            {
                string alt = Path.GetFullPath(Path.Combine(Application.StartupPath, "..", "Recuserse", fileName));
                if (File.Exists(alt)) path = alt;
            }

            if (File.Exists(path))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    using (var ms = new MemoryStream(bytes))
                    {
                        return Image.FromStream(ms);
                    }
                }
                catch { return LoadPlaceholder(); }
            }
            return LoadPlaceholder();
        }

        private Image LoadPlaceholder()
        {
            string placeholderPath = Path.Combine(Application.StartupPath, "Recuserse", PlaceholderFile);
            if (!File.Exists(placeholderPath))
            {
                string alt = Path.GetFullPath(Path.Combine(Application.StartupPath, "..", "Recuserse", PlaceholderFile));
                if (File.Exists(alt)) placeholderPath = alt;
            }

            if (File.Exists(placeholderPath))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(placeholderPath);
                    using (var ms = new MemoryStream(bytes))
                    {
                        return Image.FromStream(ms);
                    }
                }
                catch { }
            }
            return null;
        }

        // ===== ВЫБОР КЛИЕНТА =====
        private void button3_Click(object sender, EventArgs e)
        {
            client_form cf = new client_form();
            if (cf.ShowDialog() == DialogResult.OK)
            {
                if (cf.SelectedClientId > 0)
                {
                    selectedClientId = cf.SelectedClientId;
                    selectedClientName = cf.SelectedClientName ?? "Клиент не указан";
                    selectedClientPhone = cf.SelectedClientPhone ?? "-";

                    string maskedFio = MaskFio(selectedClientName);
                    string maskedPhone = MaskPhone(selectedClientPhone);

                    labelClient.Text = maskedFio;
                    labelPhone.Text = maskedPhone;
                }
            }
        }

        private string MaskFio(string fullFio)
        {
            if (string.IsNullOrWhiteSpace(fullFio)) return "Не выбран";

            string[] parts = fullFio.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 3)
            {
                return $"{parts[0]} {parts[1][0]}.{parts[2][0]}.";
            }
            else if (parts.Length == 2)
            {
                return $"{parts[0]} {parts[1][0]}.";
            }
            return fullFio;
        }

        private string MaskPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone) || phone == "-") return "-";

            string digits = new string(phone.Where(char.IsDigit).ToArray());

            if (digits.Length == 11)
            {
                return $"+7-{digits.Substring(1, 3)}-***-**-**";
            }
            else if (digits.Length == 10)
            {
                return $"+7-{digits.Substring(0, 3)}-***-**-**";
            }

            return phone;
        }

        // ===== ОФОРМЛЕНИЕ ЗАКАЗА =====
        private void button5_Click(object sender, EventArgs e)
        {
            DateTime selectedDate = dateTimePicker1.Value.Date;
            DateTime today = DateTime.Today;
            DateTime maxDate = today.AddDays(14);

            if (selectedDate < today)
            {
                MessageBox.Show(
                    $"Дату заказа нельзя указывать в прошлом.\n" +
                    $"Минимальная дата: {today:dd.MM.yyyy}",
                    "Недопустимая дата", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dateTimePicker1.Value = today;
                return;
            }

            if (selectedDate > maxDate)
            {
                MessageBox.Show(
                    $"Заказ можно оформить не более чем на 2 недели вперёд.\n" +
                    $"Максимальная дата: {maxDate:dd.MM.yyyy}",
                    "Недопустимая дата", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dateTimePicker1.Value = maxDate;
                return;
            }

            if (cartTable.Rows.Count == 0)
            {
                MessageBox.Show("Корзина пуста! Добавьте товары.", "Ошибка");
                return;
            }

            if (selectedClientId == 0)
            {
                var result = MessageBox.Show("Клиент не выбран!\nВы уверены, что хотите оформить заказ без клиента?",
                    "Внимание", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (result == DialogResult.No) return;

                var anonQuery = Db.Query("SELECT id_clients FROM Clients WHERE FIO_clients = 'Анонимный покупатель'");

                if (anonQuery.Rows.Count > 0)
                {
                    selectedClientId = Convert.ToInt32(anonQuery.Rows[0]["id_clients"]);
                }
                else
                {
                    Db.Execute("INSERT INTO Clients (FIO_clients, mobila_clients) VALUES ('Анонимный покупатель', 0)");
                    var newId = Db.Query("SELECT LAST_INSERT_ID()");
                    selectedClientId = Convert.ToInt32(newId.Rows[0][0]);
                }

                selectedClientName = "Анонимный покупатель";
                selectedClientPhone = "-";
            }

            try
            {
                int userId = Session.UserId > 0 ? Session.UserId : 11;
                int firstArticle = Convert.ToInt32(cartTable.Rows[0]["Article"]);

                var catQuery = Db.Query("SELECT Category_id FROM Products WHERE article=@a", new MySqlParameter("@a", firstArticle));
                if (catQuery.Rows.Count == 0)
                {
                    MessageBox.Show("Товар из корзины был удален из базы. Очистите корзину.", "Ошибка");
                    return;
                }

                int categoryId = Convert.ToInt32(catQuery.Rows[0]["Category_id"]);
                int dbClientId = selectedClientId > 0 ? selectedClientId : 1;

                string insertOrder = @"INSERT INTO Orders (date, FIO_clients, User_id, Status_id, Category_id) 
                                                            VALUES (@date, @client, @user, 2, @cat);  -- 2 = Завершён
                                                            SELECT LAST_INSERT_ID();";

                var dtOrder = Db.Query(insertOrder,
                    new MySqlParameter("@date", dateTimePicker1.Value.Date),
                    new MySqlParameter("@client", dbClientId),
                    new MySqlParameter("@user", userId),
                    new MySqlParameter("@cat", categoryId));

                int orderId = Convert.ToInt32(dtOrder.Rows[0][0]);

                foreach (DataRow row in cartTable.Rows)
                {
                    int article = Convert.ToInt32(row["Article"]);
                    int count = Convert.ToInt32(row["Count"]);
                    decimal price = Convert.ToDecimal(row["Price"]);

                    Db.Execute(@"INSERT INTO Order_Contents (Order_id, Product_article, count, price_per_unit) 
                        VALUES (@oid, @art, @count, @price)",
                        new MySqlParameter("@oid", orderId),
                        new MySqlParameter("@art", article),
                        new MySqlParameter("@count", count),
                        new MySqlParameter("@price", price));

                    Db.Execute("UPDATE Products SET count = count - @count WHERE article = @art",
                        new MySqlParameter("@count", count),
                        new MySqlParameter("@art", article));
                }

                string savedFilePath = CreateWordReceipt(orderId);

                try
                {
                    Process.Start(new ProcessStartInfo(savedFilePath) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось открыть чек: " + ex.Message, "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                MessageBox.Show($"Заказ №{orderId} успешно оформлен!\n\nЧек сохранен в файл:\n{savedFilePath}",
                    "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);

                cartTable.Clear();
                UpdateTotalSum();
                LoadProducts();
                GenerateOrderNumber();
                selectedClientId = 0;
                labelClient.Text = "Не выбран";
                labelPhone.Text = "-";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка оформления: " + ex.Message);
            }
        }

        // ===== ЧЕК В WORD =====
        private string CreateWordReceipt(int orderId)
        {
            string fileName = $"Чек_Заказ_{orderId}_{DateTime.Now:dd_MM_yyyy_HH_mm}.doc";
            string folderPath = Path.Combine(Application.StartupPath, "Чеки");

            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            string fullPath = Path.Combine(folderPath, fileName);

            StringBuilder sb = new StringBuilder();
            sb.Append("<html><head><meta charset='utf-8'><style>");
            sb.Append("body { font-family: 'Times New Roman', serif; font-size: 14pt; }");
            sb.Append("table { width: 100%; border-collapse: collapse; margin-top: 20px; }");
            sb.Append("th, td { border: 1px solid black; padding: 5px; text-align: left; }");
            sb.Append("th { background-color: #f2f2f2; }");
            sb.Append(".header { text-align: center; font-weight: bold; font-size: 18pt; margin-bottom: 20px; }");
            sb.Append(".footer { text-align: right; margin-top: 20px; font-weight: bold; }");
            sb.Append("</style></head><body>");

            sb.Append("<div class='header'>КАССОВЫЙ ЧЕК</div>");
            sb.Append($"<p><b>Номер заказа:</b> {orderId}</p>");
            sb.Append($"<p><b>Дата:</b> {dateTimePicker1.Value:dd.MM.yyyy HH:mm}</p>");
            sb.Append($"<p><b>Клиент:</b> {selectedClientName}</p>");
            sb.Append($"<p><b>Телефон:</b> {selectedClientPhone}</p>");

            sb.Append("<table>");
            sb.Append("<tr><th>№</th><th>Товар</th><th>Кол-во</th><th>Цена</th><th>Сумма</th></tr>");

            int index = 1;
            decimal totalWithoutDiscount = 0;
            foreach (DataRow row in cartTable.Rows)
            {
                string name = row["Name"].ToString();
                int count = Convert.ToInt32(row["Count"]);
                decimal price = Convert.ToDecimal(row["Price"]);
                decimal sum = Convert.ToDecimal(row["Sum"]);
                totalWithoutDiscount += sum;
                sb.Append($"<tr><td>{index}</td><td>{name}</td><td>{count}</td><td>{price:N2} руб.</td><td>{sum:N2} руб.</td></tr>");
                index++;
            }
            sb.Append("</table>");

            // Скидка по пятницам УБРАНА
            sb.Append("<div class='footer'>");
            sb.Append($"<p>ИТОГО К ОПЛАТЕ: {totalWithoutDiscount:N2} руб.</p>");
            sb.Append("</div>");
            sb.Append("<br><br><p>Спасибо за покупку!</p>");
            sb.Append("</body></html>");

            try
            {
                File.WriteAllText(fullPath, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения чека: " + ex.Message);
            }

            return fullPath;
        }

        // ===== ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ =====
        private int CalculateDiscount(int count)
        {
            if (count > 1000) return 20;
            if (count > 500) return 15;
            if (count > 200) return 10;
            return 0;
        }

        private void GenerateOrderNumber()
        {
            try
            {
                var dt = Db.Query("SELECT MAX(id_Order) FROM Orders");
                int maxId = dt.Rows[0][0] != DBNull.Value ? Convert.ToInt32(dt.Rows[0][0]) : 0;
                labelNumber.Text = (maxId + 1).ToString();
            }
            catch { labelNumber.Text = "1"; }
        }

        private void SelectProductInGrid(int article)
        {
            foreach (DataGridViewRow row in dataGridViewProducts.Rows)
            {
                if (Convert.ToInt32(row.Cells["Article"].Value) == article)
                {
                    row.Selected = true;
                    dataGridViewProducts.FirstDisplayedScrollingRowIndex = row.Index;
                    AddToCart_Click(null, null);
                    break;
                }
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (cartTable.Rows.Count > 0)
            {
                var result = MessageBox.Show(
                    "Вы уверены, что хотите прекратить оформление заказа?\n\n" +
                    "Текущий заказ будет сохранён со статусом «Отменён».",
                    "Подтверждение отмены",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    if (selectedClientId > 0)
                    {
                        bool success = SaveOrderToDb(1);
                        if (success)
                        {
                            cartTable.Clear();
                            UpdateTotalSum();
                            LoadProducts();
                            GenerateOrderNumber();
                            selectedClientId = 0;
                            labelClient.Text = "Не выбран";
                            labelPhone.Text = "-";
                        }
                    }
                    else
                    {
                        MessageBox.Show("Клиент не выбран. Заказ не будет сохранён в базе.",
                            "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        cartTable.Clear();
                        UpdateTotalSum();
                        selectedClientId = 0;
                        labelClient.Text = "Не выбран";
                        labelPhone.Text = "-";
                    }
                }
                else
                {
                    return;
                }
            }

            this.Hide();
            new selerr_menu().ShowDialog();
            this.Show();
        }

        private bool SaveOrderToDb(int statusId)
        {
            try
            {
                if (cartTable.Rows.Count == 0)
                {
                    return true;
                }

                int userId = Session.UserId > 0 ? Session.UserId : 11;
                int firstArticle = Convert.ToInt32(cartTable.Rows[0]["Article"]);

                var catQuery = Db.Query("SELECT Category_id FROM Products WHERE article=@a", new MySqlParameter("@a", firstArticle));
                if (catQuery.Rows.Count == 0)
                {
                    MessageBox.Show("Товар из корзины был удален из базы. Очистите корзину.", "Ошибка");
                    return false;
                }

                int categoryId = Convert.ToInt32(catQuery.Rows[0]["Category_id"]);
                int dbClientId = selectedClientId > 0 ? selectedClientId : 1;

                string insertOrder = @"
            INSERT INTO Orders (date, FIO_clients, User_id, Status_id, Category_id) 
            VALUES (@date, @client, @user, @status, @cat);
            SELECT LAST_INSERT_ID();";

                var dtOrder = Db.Query(insertOrder,
                    new MySqlParameter("@date", dateTimePicker1.Value.Date),
                    new MySqlParameter("@client", dbClientId),
                    new MySqlParameter("@user", userId),
                    new MySqlParameter("@status", statusId),
                    new MySqlParameter("@cat", categoryId));

                int orderId = Convert.ToInt32(dtOrder.Rows[0][0]);

                foreach (DataRow row in cartTable.Rows)
                {
                    int article = Convert.ToInt32(row["Article"]);
                    int count = Convert.ToInt32(row["Count"]);
                    decimal price = Convert.ToDecimal(row["Price"]);

                    Db.Execute(@"INSERT INTO Order_Contents (Order_id, Product_article, count, price_per_unit) 
                VALUES (@oid, @art, @count, @price)",
                        new MySqlParameter("@oid", orderId),
                        new MySqlParameter("@art", article),
                        new MySqlParameter("@count", count),
                        new MySqlParameter("@price", price));

                    if (statusId == 2)
                    {
                        Db.Execute("UPDATE Products SET count = count - @count WHERE article = @art",
                            new MySqlParameter("@count", count),
                            new MySqlParameter("@art", article));
                    }
                }

                if (statusId == 2)
                {
                    string savedFilePath = CreateWordReceipt(orderId);
                    try { Process.Start(new ProcessStartInfo(savedFilePath) { UseShellExecute = true }); } catch { }

                    MessageBox.Show($"Заказ №{orderId} успешно оформлен!\n\nЧек сохранен в файл:\n{savedFilePath}",
                        "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"Заказ №{orderId} сохранён со статусом «Отменён».",
                        "Отмена заказа", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения заказа: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {
            DateTime today = DateTime.Today;
            DateTime maxDate = today.AddDays(14);

            if (dateTimePicker1.Value.Date < today)
                dateTimePicker1.Value = today;
            else if (dateTimePicker1.Value.Date > maxDate)
                dateTimePicker1.Value = maxDate;

            UpdateTotalSum();
        }

        private void dateTimePicker1_Validating(object sender, System.ComponentModel.CancelEventArgs e)
        {
            DateTime today = DateTime.Today;
            DateTime maxDate = today.AddDays(14);
            DateTime selected = dateTimePicker1.Value.Date;

            if (selected < today || selected > maxDate)
            {
                e.Cancel = true;
                MessageBox.Show(
                    $"Допустимый диапазон дат: {today:dd.MM.yyyy} — {maxDate:dd.MM.yyyy}",
                    "Недопустимая дата", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dateTimePicker1.Value = selected < today ? today : maxDate;
            }
        }
    }
}