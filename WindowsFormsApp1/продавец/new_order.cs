using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Linq;
using System.Diagnostics; // ДОБАВЛЕНО для Process.Start
using MySql.Data.MySqlClient;

namespace WindowsFormsApp1
{
    public partial class new_order : Form
    {
        private DataTable cartTable;
        private int selectedClientId = 0;
        private string selectedClientName = "Не выбран";
        private string selectedClientPhone = "-";

        public new_order()
        {
            InitializeComponent();
        }

        private void new_order_Load(object sender, EventArgs e)
        {
            // === ДАТА ЗАКАЗА ТОЛЬКО СЕГОДНЯШНЯЯ ===
            DateTime today = DateTime.Today;

            dateTimePicker1.MinDate = today;
            dateTimePicker1.MaxDate = today;  // Максимальная дата = сегодня
            dateTimePicker1.Value = today;
            dateTimePicker1.Format = DateTimePickerFormat.Custom;
            dateTimePicker1.CustomFormat = "dd.MM.yyyy";
            dateTimePicker1.ShowUpDown = false;
            dateTimePicker1.Enabled = false;  // БЛОКИРУЕМ ВОЗМОЖНОСТЬ ИЗМЕНЕНИЯ

            // Настройка таблиц
            dataGridViewProducts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridViewProducts.MultiSelect = false;
            dataGridViewProducts.ReadOnly = true;

            dataGridViewCart.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridViewCart.MultiSelect = false;
            dataGridViewCart.ReadOnly = true;

            dataGridView3.AllowUserToAddRows = false;
            dataGridView3.AllowUserToDeleteRows = false;
            dataGridView3.ReadOnly = true;
            dataGridView3.RowHeadersVisible = false;
            dataGridView3.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView3.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView3.MultiSelect = false;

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

        // ДОБАВЛЕНИЕ В КОРЗИНУ
        private void AddToCart_Click(object sender, EventArgs e)
        {
            if (dataGridViewProducts.CurrentRow == null)
            {
                MessageBox.Show("Выберите товар в таблице!", "Ошибка");
                return;
            }

            var row = dataGridViewProducts.CurrentRow;

            if (row.Cells["Артикул"].Value == null || row.Cells["Артикул"].Value == DBNull.Value)
            {
                MessageBox.Show("Некорректные данные товара!", "Ошибка");
                return;
            }

            int article = Convert.ToInt32(row.Cells["Артикул"].Value);
            string name = row.Cells["Название"].Value?.ToString() ?? "";
            decimal price = Convert.ToDecimal(row.Cells["Цена"].Value);
            int stock = Convert.ToInt32(row.Cells["Наличие"].Value);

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

        // УДАЛЕНИЕ ИЗ КОРЗИНЫ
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

        private void dataGridViewProducts_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) AddToCart_Click(sender, e);
        }

        // ВЫВОД КАРТИНКИ И СОСТАВА
        private void dataGridViewProducts_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridViewProducts.Rows[e.RowIndex];

            LoadPhotoIntoPictureBox(row.Cells["Фото"].Value?.ToString());

            try
            {
                int article = Convert.ToInt32(row.Cells["Артикул"].Value);

                var dt = Db.Query("SELECT descriptions FROM Products WHERE article = @a",
                    new MySqlParameter("@a", article));

                string description = "Описание отсутствует";
                if (dt.Rows.Count > 0 && dt.Rows[0]["descriptions"] != DBNull.Value)
                {
                    description = dt.Rows[0]["descriptions"].ToString();
                }

                DataTable infoTable = new DataTable();
                infoTable.Columns.Add("Характеристика", typeof(string));
                infoTable.Columns.Add("Значение", typeof(string));

                infoTable.Rows.Add("Артикул", article.ToString());
                infoTable.Rows.Add("Название", row.Cells["Название"].Value?.ToString());
                infoTable.Rows.Add("Цена", $"{row.Cells["Цена"].Value} руб.");
                infoTable.Rows.Add("Наличие", $"{row.Cells["Наличие"].Value} шт.");
                infoTable.Rows.Add("Описание", description);

                dataGridView3.DataSource = infoTable;
                dataGridView3.Columns[0].Width = 100;
                dataGridView3.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка состава: " + ex.Message);
            }
        }

        // ПЛЮСИК В КОРЗИНЕ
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

        // ПОДСЧЕТ СУММЫ
        private void UpdateTotalSum()
        {
            // Защита от вызова до инициализации корзины
            if (cartTable == null) return;

            decimal totalWithoutDiscount = 0;
            foreach (DataRow row in cartTable.Rows)
                totalWithoutDiscount += Convert.ToDecimal(row["Sum"]);

            // Скидка считается от ДАТЫ ЗАКАЗА
            DateTime orderDate = dateTimePicker1.Value.Date;
            decimal discountPercent = orderDate.DayOfWeek == DayOfWeek.Friday ? 10 : 0;
            decimal discountAmount = totalWithoutDiscount * (discountPercent / 100);
            decimal totalWithDiscount = totalWithoutDiscount - discountAmount;

            label7.Text = $"{totalWithoutDiscount:N2} руб.";
            label8.Text = $"{discountAmount:N2} руб. ({discountPercent}%)";
            label4.Text = $"{totalWithDiscount:N2} руб.";
        }

        private void LoadPhotoIntoPictureBox(string fileName)
        {
            pictureBox2.Image = null;
            if (string.IsNullOrWhiteSpace(fileName)) return;

            string baseDir = Application.StartupPath;

            string path1 = Path.Combine(baseDir, "Recuserse", fileName);
            string path2 = Path.Combine(baseDir, "..", "..", "Recuserse", fileName);
            string path3 = Path.Combine(baseDir, fileName);

            string finalPath = null;

            if (File.Exists(path1)) finalPath = path1;
            else if (File.Exists(path2)) finalPath = path2;
            else if (File.Exists(path3)) finalPath = path3;

            if (finalPath == null)
            {
                string altFileName = Path.ChangeExtension(fileName, ".png");
                string altPath1 = Path.Combine(baseDir, "Recuserse", altFileName);
                string altPath2 = Path.Combine(baseDir, "..", "..", "Recuserse", altFileName);

                if (File.Exists(altPath1)) finalPath = altPath1;
                else if (File.Exists(altPath2)) finalPath = altPath2;
            }

            if (finalPath != null)
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(finalPath);
                    using (var ms = new MemoryStream(bytes))
                    {
                        pictureBox2.Image = Image.FromStream(ms);
                    }
                }
                catch { /* Игнорируем ошибки */ }
            }
        }

        // ВЫБОР КЛИЕНТА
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

        // ОФОРМЛЕНИЕ ЗАКАЗА
        private void button5_Click(object sender, EventArgs e)
        {
            // === КОНТРОЛЬ ДАТЫ ЗАКАЗА ===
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

                // Ищем "Анонимного клиента" в базе
                var anonQuery = Db.Query("SELECT id_clients FROM Clients WHERE FIO_clients = 'Анонимный покупатель'");

                if (anonQuery.Rows.Count > 0)
                {
                    selectedClientId = Convert.ToInt32(anonQuery.Rows[0]["id_clients"]);
                }
                else
                {
                    // Если такого нет — создаем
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

                // Открываем чек в Word (или ассоциированной программе)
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

                // Очистка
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

            // Скидка считается от ДАТЫ ЗАКАЗА
            DateTime orderDate = dateTimePicker1.Value.Date;
            decimal discountPercent = orderDate.DayOfWeek == DayOfWeek.Friday ? 10 : 0;
            decimal discountAmount = totalWithoutDiscount * (discountPercent / 100);
            decimal totalWithDiscount = totalWithoutDiscount - discountAmount;

            sb.Append("<div class='footer'>");
            sb.Append($"<p>Сумма без скидки: {totalWithoutDiscount:N2} руб.</p>");
            if (discountPercent > 0)
                sb.Append($"<p>Скидка ({discountPercent}%): {discountAmount:N2} руб.</p>");
            sb.Append($"<p>ИТОГО К ОПЛАТЕ: {totalWithDiscount:N2} руб.</p>");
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

        private void LoadProducts()
        {
            try
            {
                var dt = Db.Query(@"
                    SELECT p.article AS 'Артикул', p.name_product AS 'Название', 
                           p.price AS 'Цена', p.count AS 'Наличие', p.photo AS 'Фото'
                    FROM Products p
                    WHERE p.count > 0 
                    ORDER BY p.name_product");

                dataGridViewProducts.DataSource = dt;
                if (dataGridViewProducts.Columns.Contains("Фото"))
                    dataGridViewProducts.Columns["Фото"].Visible = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message);
            }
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
                if (Convert.ToInt32(row.Cells["Артикул"].Value) == article)
                {
                    row.Selected = true;
                    dataGridViewProducts.FirstDisplayedScrollingRowIndex = row.Index;
                    AddToCart_Click(null, null);
                    break;
                }
            }
        }

        //  метода button4_Click (Выход)
        private void button4_Click(object sender, EventArgs e)
        {
            // Если корзина НЕ пуста, предлагаем отменить заказ
            if (cartTable.Rows.Count > 0)
            {
                var result = MessageBox.Show(
                    "Вы уверены, что хотите прекратить оформление заказа?\n\n" +
                    "Текущий заказ будет сохранён со статусом «Отменён».",
                    "Подтверждение отмены",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    // --- ПРОВЕРКА: ЗАПИСЫВАЕМ ТОЛЬКО ЕСЛИ ВЫБРАН КЛИЕНТ ---
                    if (selectedClientId > 0)
                    {
                        bool success = SaveOrderToDb(1); // 1 = Отменён
                        if (success)
                        {
                            // Очищаем корзину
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
                        // Клиент не выбран — просто очищаем корзину и выходим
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
                    return; // Пользователь передумал выходить
                }
            }

            // Переход в меню
            this.Hide();
            new selerr_menu().ShowDialog();
            this.Show();
        }

        private bool SaveOrderToDb(int statusId)
        {
            try
            {
                // ЗАЩИТА: Если корзина пуста, сохранять нечего
                if (cartTable.Rows.Count == 0)
                {
                    return true; // Просто выходим, ничего не сохраняя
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

            // Пересчёт скидки при смене даты заказа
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