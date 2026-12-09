using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WindowsFormsApp1
{
    public partial class Products : Form
    {
        private int selectedArticle = 0;
        private string selectedPhotoFile = "";
        private int currentPage = 0;
        private const int PageSize = 15; // Количество товаров на странице
                                         // Переменные для проверки изменений
        private string oldName = "";
        private string oldDescription = "";
        private int oldCount = 0;
        private decimal oldPrice = 0m;
        private int oldCategoryId = 0;
        private string oldPhotoFile = "";

        // Имя файла-заглушки (лежит в папке Recuserse)
        private const string PlaceholderFile = "p1013.png";

        public Products()
        {
            InitializeComponent();
        }

        private void Products_Load(object sender, EventArgs e)
        {
            LoadCategories();
            LoadSortModes();
            LoadProducts();

            textBox2.ReadOnly = true;
            textBox2.BackColor = Color.LightGray;

            button1.Enabled = false;
            button2.Enabled = false;

            GenerateNewArticle();

            textBox5.KeyPress += OnlyDigits_KeyPress;
            textBox6.KeyPress += OnlyDigits_KeyPress;
            textBox3.KeyPress += OnlyLettersAndDigits_KeyPress;
        }

        // Генерация следующего артикула
        private void GenerateNewArticle()
        {
            try
            {
                var dt = Db.Query("SELECT MAX(article) FROM Products");
                if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                {
                    int maxArticle = Convert.ToInt32(dt.Rows[0][0]);
                    textBox2.Text = (maxArticle + 1).ToString();
                }
                else
                {
                    textBox2.Text = "1001";
                }
            }
            catch
            {
                textBox2.Text = "1001";
            }
        }

        private void LoadCategories()
        {
            comboBox1.SelectedIndexChanged -= comboBox1_SelectedIndexChanged;

            var dt = Db.Query("SELECT id_Category, name FROM Categories ORDER BY id_Category");

            DataRow allRow = dt.NewRow();
            allRow["id_Category"] = 0;
            allRow["name"] = "Все категории";
            dt.Rows.InsertAt(allRow, 0);

            comboBox1.DataSource = dt;
            comboBox1.DisplayMember = "name";
            comboBox1.ValueMember = "id_Category";
            comboBox1.SelectedIndex = 0;

            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;

            var dtEdit = Db.Query("SELECT id_Category, name FROM Categories ORDER BY id_Category");
            comboBox3.DataSource = dtEdit;
            comboBox3.DisplayMember = "name";
            comboBox3.ValueMember = "id_Category";
        }

        private void LoadSortModes()
        {
            comboBox2.SelectedIndexChanged -= comboBox2_SelectedIndexChanged;

            comboBox2.Items.Clear();
            comboBox2.Items.Add("Без сортировки");
            comboBox2.Items.Add("Название (А-Я)");
            comboBox2.Items.Add("Название (Я-А)");
            comboBox2.Items.Add("Цена (по возрастанию)");
            comboBox2.Items.Add("Цена (по убыванию)");
            comboBox2.SelectedIndex = 0;

            comboBox2.SelectedIndexChanged += comboBox2_SelectedIndexChanged;
        }

        private int GetSelectedCategoryId()
        {
            if (comboBox1.SelectedItem is DataRowView drv)
            {
                object val = drv["id_Category"];
                if (val == null || val == DBNull.Value) return 0;
                return Convert.ToInt32(val);
            }
            return 0;
        }

        // ===== ЗАГРУЗКА ТОВАРОВ =====
        private void LoadProducts()
        {
            string sql = @"
                SELECT p.article       AS 'Артикул',
                       p.name_product  AS 'Название',
                       p.descriptions  AS 'Описание',
                       p.count         AS 'Кол-во',
                       p.price         AS 'Цена',
                       c.name          AS 'Категория',
                       p.photo         AS 'ФотоФайл'
                FROM Products p
                JOIN Categories c ON c.id_Category = p.Category_id
                WHERE 1=1";

            var parameters = new List<MySqlParameter>();

            string search = textBox1.Text.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                sql += " AND (p.article LIKE @s OR p.name_product LIKE @s)";
                parameters.Add(new MySqlParameter("@s", "%" + search + "%"));
            }

            int categoryId = GetSelectedCategoryId();
            if (categoryId != 0)
            {
                sql += " AND p.Category_id = @cid";
                parameters.Add(new MySqlParameter("@cid", categoryId));
            }

            switch (comboBox2.SelectedIndex)
            {
                case 1: sql += " ORDER BY p.name_product ASC"; break;
                case 2: sql += " ORDER BY p.name_product DESC"; break;
                case 3: sql += " ORDER BY p.price ASC"; break;
                case 4: sql += " ORDER BY p.price DESC"; break;
                default: sql += " ORDER BY p.article DESC"; break;
            }

            DataTable dt;
            try
            {
                dt = Db.Query(sql, parameters.ToArray());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            dataGridView1.DataSource = dt;

            if (dataGridView1.Columns.Contains("ФотоФайл"))
                dataGridView1.Columns["ФотоФайл"].Visible = false;
            if (dataGridView1.Columns.Contains("Описание"))
                dataGridView1.Columns["Описание"].Visible = false;

            textBox7.Text = dt.Rows.Count.ToString();

            decimal totalSum = 0;
            foreach (DataRow row in dt.Rows)
            {
                decimal price = Convert.ToDecimal(row["Цена"]);
                int count = Convert.ToInt32(row["Кол-во"]);
                totalSum += price * count;
            }
            label12.Text = $"Сумма всех товаров: {totalSum:N2} руб.";

            selectedArticle = 0;
            button1.Enabled = false;
            button2.Enabled = false;

            Pagination();
        }

        private void textBox1_TextChanged(object sender, EventArgs e) { currentPage = 0; LoadProducts(); }
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e) { currentPage = 0; LoadProducts(); }
        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e) { currentPage = 0; LoadProducts(); }

        // ===== ПАГИНАЦИЯ =====
        void Pagination()
        {
            for (int j = 0, count = this.Controls.Count; j < count; ++j)
            {
                this.Controls.RemoveByKey("page" + j);
            }

            int rowCount = dataGridView1.Rows.Count;
            if (dataGridView1.AllowUserToAddRows && rowCount > 0)
                rowCount--;

            int size = rowCount / PageSize;
            if (rowCount % PageSize != 0) size += 1;

            if (size == 0) return;

            LinkLabel[] ll = new LinkLabel[size];

            int x = dataGridView1.Left;
            int y = dataGridView1.Bottom + 10;
            int step = 30;

            for (int i = 0; i < size; ++i)
            {
                ll[i] = new LinkLabel();
                ll[i].Text = Convert.ToString(i + 1);
                ll[i].Name = "page" + i;
                ll[i].AutoSize = true;
                ll[i].Font = new Font("Microsoft Sans Serif", 10F, FontStyle.Bold);
                ll[i].Location = new Point(x, y);
                ll[i].Click += new EventHandler(LinkLabel_Click);
                this.Controls.Add(ll[i]);

                x += step;
            }

            if (currentPage >= 0 && currentPage < size)
            {
                ll[currentPage].LinkBehavior = LinkBehavior.NeverUnderline;
                ll[currentPage].LinkColor = Color.Coral;
            }
            else
            {
                currentPage = 0;
                ll[0].LinkBehavior = LinkBehavior.NeverUnderline;
                ll[0].LinkColor = Color.Coral;
            }

            ShowPage(currentPage, PageSize);
        }

        private void LinkLabel_Click(object sender, EventArgs e)
        {
            foreach (var ctrl in this.Controls)
            {
                if (ctrl is LinkLabel link)
                {
                    link.LinkBehavior = LinkBehavior.AlwaysUnderline;
                    link.LinkColor = Color.Blue;
                }
            }

            LinkLabel l = sender as LinkLabel;
            l.LinkBehavior = LinkBehavior.NeverUnderline;
            l.LinkColor = Color.Coral;

            currentPage = Convert.ToInt32(l.Text) - 1;

            dataGridView1.ClearSelection();
            ShowPage(currentPage, PageSize);
        }

        private void ShowPage(int pageIndex, int sizePage)
        {
            dataGridView1.CurrentCell = null;

            int countRows = dataGridView1.Rows.Count;
            int start = pageIndex * sizePage;
            int stop = (countRows - start) >= sizePage ? start + sizePage : countRows;

            for (int j = 0; j < countRows; ++j)
            {
                dataGridView1.Rows[j].Visible = (j >= start && j < stop);
            }
        }

        // ===== ЗАГРУЗКА КАРТИНКИ (с заглушкой) =====
        private void LoadPhotoToPictureBox(string fileName)
        {
            pictureBox1.Image = null;

            // Если имя файла пустое — сразу показываем заглушку
            if (string.IsNullOrWhiteSpace(fileName))
            {
                LoadPlaceholder();
                return;
            }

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
                        pictureBox1.Image = Image.FromStream(ms);
                        pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }
                catch
                {
                    LoadPlaceholder();
                }
            }
            else
            {
                LoadPlaceholder();
            }
        }

        // Метод загрузки заглушки (p1013.png)
        private void LoadPlaceholder()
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
                        pictureBox1.Image = Image.FromStream(ms);
                        pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }
                catch { }
            }
        }

        // ===== КНОПКА "ДОБАВИТЬ ТОВАР" =====
        private void button3_Click(object sender, EventArgs e)
        {
            if (!ValidateFields(out string err))
            {
                MessageBox.Show(err, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string query = @"INSERT INTO Products 
                    (article, name_product, descriptions, count, price, photo, Category_id) 
                    VALUES (@art, @name, @desc, @count, @price, @photo, @catId)";

                MySqlParameter[] parameters = {
                    new MySqlParameter("@art", textBox2.Text.Trim()),
                    new MySqlParameter("@name", textBox3.Text.Trim()),
                    new MySqlParameter("@desc", textBox4.Text.Trim()),
                    new MySqlParameter("@count", Convert.ToInt32(textBox6.Text)),
                    new MySqlParameter("@price", Convert.ToDecimal(textBox5.Text)),
                    new MySqlParameter("@photo", string.IsNullOrEmpty(selectedPhotoFile) ? (object)DBNull.Value : selectedPhotoFile),
                    new MySqlParameter("@catId", comboBox3.SelectedValue)
                };

                Db.Execute(query, parameters);
                MessageBox.Show("Товар успешно добавлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ClearFields();
                LoadProducts();
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1062)
                    MessageBox.Show("Товар с таким артикулом уже существует!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    MessageBox.Show("Ошибка БД: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ===== КНОПКА "РЕДАКТИРОВАТЬ ТОВАР" =====
        private void button2_Click(object sender, EventArgs e)
        {
            if (selectedArticle == 0)
            {
                MessageBox.Show("Выберите товар в таблице!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!ValidateFields(out string err))
            {
                MessageBox.Show(err, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Получаем текущие значения из полей формы
            string newName = textBox3.Text.Trim();
            string newDesc = textBox4.Text.Trim();
            int newCount = Convert.ToInt32(textBox6.Text);
            decimal newPrice = Convert.ToDecimal(textBox5.Text);
            int newCatId = Convert.ToInt32(comboBox3.SelectedValue);
            string newPhotoFile = selectedPhotoFile; // имя файла фото

            // Определяем, были ли внесены изменения
            bool isNameChanged = newName != oldName;
            bool isDescChanged = newDesc != oldDescription;
            bool isCountChanged = newCount != oldCount;
            bool isPriceChanged = newPrice != oldPrice;
            bool isCategoryChanged = newCatId != oldCategoryId;
            bool isPhotoChanged = newPhotoFile != oldPhotoFile;

            if (!isNameChanged && !isDescChanged && !isCountChanged &&
                !isPriceChanged && !isCategoryChanged && !isPhotoChanged)
            {
                MessageBox.Show("Вы не внесли никаких изменений.", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show($"Сохранить изменения для артикула {selectedArticle}?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                // Формируем запрос динамически — обновляем только изменённые поля
                List<string> setClauses = new List<string>();
                var parameters = new List<MySqlParameter>
        {
            new MySqlParameter("@art", selectedArticle)
        };

                if (isNameChanged) { setClauses.Add("name_product = @name"); parameters.Add(new MySqlParameter("@name", newName)); }
                if (isDescChanged) { setClauses.Add("descriptions = @desc"); parameters.Add(new MySqlParameter("@desc", newDesc)); }
                if (isCountChanged) { setClauses.Add("count = @count"); parameters.Add(new MySqlParameter("@count", newCount)); }
                if (isPriceChanged) { setClauses.Add("price = @price"); parameters.Add(new MySqlParameter("@price", newPrice)); }
                if (isCategoryChanged) { setClauses.Add("Category_id = @catId"); parameters.Add(new MySqlParameter("@catId", newCatId)); }
                if (isPhotoChanged) { setClauses.Add("photo = @photo"); parameters.Add(new MySqlParameter("@photo", string.IsNullOrEmpty(newPhotoFile) ? (object)DBNull.Value : newPhotoFile)); }

                string query = $"UPDATE Products SET {string.Join(", ", setClauses)} WHERE article = @art";

                Db.Execute(query, parameters.ToArray());
                MessageBox.Show("Товар обновлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadProducts();
            }
            catch (MySqlException ex)
            {
                MessageBox.Show("Ошибка БД: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ===== КНОПКА "УДАЛИТЬ ТОВАР" =====
        private void button1_Click(object sender, EventArgs e)
        {
            if (selectedArticle == 0)
            {
                MessageBox.Show("Выберите товар в таблице!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Удалить товар с артикулом {selectedArticle}?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                Db.Execute("DELETE FROM Products WHERE article=@art", new MySqlParameter("@art", selectedArticle));
                MessageBox.Show("Товар удален!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadProducts();
            }
            catch (MySqlException)
            {
                MessageBox.Show("Нельзя удалить: товар используется в заказах!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ===== РАБОТА С ФОТО (КОПИРОВАНИЕ В ПАПКУ) =====
        private void button8_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // 1. Получаем имя файла
                    selectedPhotoFile = Path.GetFileName(ofd.FileName);

                    // 2. Определяем папку назначения (bin\Debug\Recuserse)
                    string destFolder = Path.Combine(Application.StartupPath, "Recuserse");

                    // Если папки нет — создаём её
                    if (!Directory.Exists(destFolder))
                        Directory.CreateDirectory(destFolder);

                    // 3. Формируем полный путь назначения
                    string destPath = Path.Combine(destFolder, selectedPhotoFile);

                    // 4. КОПИРУЕМ файл из места, где вы его выбрали, в папку Recuserse
                    File.Copy(ofd.FileName, destPath, true);

                    // 5. Загружаем картинку для предпросмотра
                    byte[] bytes = File.ReadAllBytes(destPath);
                    using (var ms = new MemoryStream(bytes))
                    {
                        pictureBox1.Image = Image.FromStream(ms);
                        pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка загрузки фото: " + ex.Message);
                }
            }
        }

        private void button7_Click(object sender, EventArgs e) => button8_Click(sender, e);

        private void button6_Click(object sender, EventArgs e)
        {
            // При удалении фото ставим заглушку
            pictureBox1.Image = null;
            selectedPhotoFile = "";
            LoadPlaceholder();
        }

        // ===== КНОПКА "СБРОС" =====
        private void button5_Click(object sender, EventArgs e)
        {
            currentPage = 0;

            textBox1.TextChanged -= textBox1_TextChanged;
            comboBox1.SelectedIndexChanged -= comboBox1_SelectedIndexChanged;
            comboBox2.SelectedIndexChanged -= comboBox2_SelectedIndexChanged;

            textBox1.Clear();
            comboBox1.SelectedIndex = 0;
            comboBox2.SelectedIndex = 0;

            textBox1.TextChanged += textBox1_TextChanged;
            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;
            comboBox2.SelectedIndexChanged += comboBox2_SelectedIndexChanged;

            ClearFields();
            LoadProducts();
        }

        // ===== КНОПКА "ВЫХОД" =====
        private void button4_Click(object sender, EventArgs e)
        {
            this.Hide();
            new menu_product().ShowDialog();
            this.Show();
        }

        private void ClearFields()
        {
            textBox3.Clear();
            textBox4.Clear();
            textBox5.Clear();
            textBox6.Clear();
            comboBox3.SelectedIndex = -1;
            pictureBox1.Image = null;

            selectedArticle = 0;
            selectedPhotoFile = "";

            button1.Enabled = false;
            button2.Enabled = false;

            GenerateNewArticle();

            // При очистке показываем заглушку
            LoadPlaceholder();
        }

        private bool ValidateFields(out string error)
        {
            error = "";

            if (string.IsNullOrWhiteSpace(textBox2.Text))
            {
                error = "Ошибка генерации артикула. Обновите форму.";
                return false;
            }

            string name = textBox3.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Введите наименование товара!";
                return false;
            }
            if (name.Length < 2 || name.Length > 50)
            {
                error = "Наименование должно быть от 2 до 50 символов!";
                return false;
            }

            if (!decimal.TryParse(textBox5.Text.Trim(), out decimal price) || price <= 0 || price > 1000000)
            {
                error = "Введите корректную стоимость (от 0 до 1 000 000)!";
                return false;
            }

            if (!int.TryParse(textBox6.Text.Trim(), out int count) || count < 0 || count > 9999)
            {
                error = "Введите корректное количество (от 0 до 9999)!";
                return false;
            }

            if (comboBox3.SelectedIndex == -1)
            {
                error = "Выберите категорию!";
                return false;
            }

            return true;
        }

        private void dataGridView1_CellClick_1(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridView1.Rows[e.RowIndex];

            if (row.Cells["Артикул"].Value != null && row.Cells["Артикул"].Value != DBNull.Value)
            {
                selectedArticle = Convert.ToInt32(row.Cells["Артикул"].Value);

                textBox2.Text = selectedArticle.ToString();
                textBox3.Text = row.Cells["Название"].Value?.ToString();
                textBox4.Text = row.Cells["Описание"].Value?.ToString();
                textBox5.Text = row.Cells["Цена"].Value?.ToString();
                textBox6.Text = row.Cells["Кол-во"].Value?.ToString();

                string catName = row.Cells["Категория"].Value?.ToString();
                comboBox3.Text = catName;

                selectedPhotoFile = row.Cells["ФотоФайл"].Value?.ToString() ?? "";
                LoadPhotoToPictureBox(selectedPhotoFile);

                button1.Enabled = true;
                button2.Enabled = true;

                // Сохраняем старые значения для сравнения изменений
                oldName = row.Cells["Название"].Value?.ToString() ?? "";
                oldDescription = row.Cells["Описание"].Value?.ToString() ?? "";
                oldCount = Convert.ToInt32(row.Cells["Кол-во"].Value);
                oldPrice = Convert.ToDecimal(row.Cells["Цена"].Value);

                // Получаем ID категории по её названию из таблицы Categories
                var dtCat = Db.Query("SELECT id_Category FROM Categories WHERE name = @name",
                    new MySqlParameter("@name", catName));
                oldCategoryId = dtCat.Rows.Count > 0 ? Convert.ToInt32(dtCat.Rows[0][0]) : 0;

                oldPhotoFile = selectedPhotoFile; // имя файла фото
            }
        }

        private void OnlyDigits_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != '.' && e.KeyChar != ',')
            {
                e.Handled = true;
            }

            if ((e.KeyChar == '.' || e.KeyChar == ',') &&
                ((sender as TextBox).Text.Contains(".") || (sender as TextBox).Text.Contains(",")))
            {
                e.Handled = true;
            }
        }

        private void OnlyLettersAndDigits_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsLetterOrDigit(e.KeyChar) && e.KeyChar != ' ' && e.KeyChar != '-' && e.KeyChar != '/')
            {
                e.Handled = true;
            }
        }

        private void textBox4_TextChanged(object sender, EventArgs e)
        {
            // Оставляем только русские буквы и пробелы
            string text = textBox4.Text;
            string filtered = Regex.Replace(text, @"[^А-Яа-яЁё\s]", "");
            if (filtered != text)
            {
                int selStart = textBox4.SelectionStart;
                textBox4.Text = filtered;
                textBox4.SelectionStart = Math.Min(selStart, filtered.Length);
            }
        }

        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем управляющие клавиши (Backspace, Delete, стрелки)
            if (char.IsControl(e.KeyChar))
                return;

            string ch = e.KeyChar.ToString();

            // Разрешаем только русские буквы и пробел
            if (!Regex.IsMatch(ch, @"[А-Яа-яЁё ]"))
            {
                e.Handled = true; // блокируем любой другой символ
            }
        }

        private void textBox6_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем Backspace, Delete, стрелки и другие системные клавиши
            if (char.IsControl(e.KeyChar))
                return;

            // Разрешаем только цифры 0-9
            if (!char.IsDigit(e.KeyChar))
            {
                e.Handled = true; // блокируем ввод любого другого символа
            }
        }

        private void textBox3_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем управляющие клавиши (Backspace, Delete, стрелки и т.д.)
            if (char.IsControl(e.KeyChar))
                return;

            string ch = e.KeyChar.ToString();

            // Разрешаем: русские буквы, английские буквы и пробел
            if (!Regex.IsMatch(ch, @"[А-Яа-яЁёA-Za-z ]"))
            {
                e.Handled = true; // запрещаем ввод любого другого символа
            }
        }

        private void textBox4_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем управляющие клавиши (Backspace, Delete, стрелки и т.д.)
            if (char.IsControl(e.KeyChar))
                return;

            string ch = e.KeyChar.ToString();

            // Разрешаем: русские буквы, английские буквы и пробел
            if (!Regex.IsMatch(ch, @"[А-Яа-яЁёA-Za-z ]"))
            {
                e.Handled = true; // запрещаем ввод любого другого символа
            }
        }

        private void textBox5_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем управляющие клавиши (Backspace, Delete, стрелки)
            if (char.IsControl(e.KeyChar))
                return;

            // Разрешаем только цифры и одну точку-разделитель
            if (!char.IsDigit(e.KeyChar) && e.KeyChar != '.')
            {
                e.Handled = true; // блокируем всё остальное
                return;
            }

            // Запрещаем вводить вторую точку в поле
            TextBox tb = sender as TextBox;
            if (e.KeyChar == '.' && tb.Text.Contains("."))
            {
                e.Handled = true;
            }
        }
    }
}