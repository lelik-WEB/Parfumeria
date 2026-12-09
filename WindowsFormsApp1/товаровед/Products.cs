using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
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
        private const int PageSize = 2;

        // Переменные для проверки изменений
        private string oldName = "";
        private string oldDescription = "";
        private int oldCount = 0;
        private decimal oldPrice = 0m;
        private int oldCategoryId = 0;
        private string oldPhotoFile = "";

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

        // ===== ЗАГРУЗКА ТОВАРОВ (МАКЕТ) =====
        private void LoadProducts()
        {
            string baseSql = @"
                FROM Products p
                JOIN Categories c ON c.id_Category = p.Category_id
                WHERE 1=1";

            var parameters = new List<MySqlParameter>();

            string search = textBox1.Text.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                baseSql += " AND (p.article LIKE @s OR p.name_product LIKE @s)";
                parameters.Add(new MySqlParameter("@s", "%" + search + "%"));
            }

            int categoryId = GetSelectedCategoryId();
            if (categoryId != 0)
            {
                baseSql += " AND p.Category_id = @cid";
                parameters.Add(new MySqlParameter("@cid", categoryId));
            }

            string countSql = "SELECT COUNT(*) " + baseSql;
            int totalRows = Convert.ToInt32(Db.Query(countSql, parameters.ToArray()).Rows[0][0]);

            string orderBy = "ORDER BY p.article DESC";
            switch (comboBox2.SelectedIndex)
            {
                case 1: orderBy = "ORDER BY p.name_product ASC"; break;
                case 2: orderBy = "ORDER BY p.name_product DESC"; break;
                case 3: orderBy = "ORDER BY p.price ASC"; break;
                case 4: orderBy = "ORDER BY p.price DESC"; break;
            }

            string dataSql = "SELECT p.article, p.name_product, p.descriptions, p.count, p.price, c.name AS category_name, p.photo "
                             + baseSql + " " + orderBy
                             + $" LIMIT {PageSize} OFFSET {currentPage * PageSize}";

            try
            {
                DataTable dt = Db.Query(dataSql, parameters.ToArray());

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
                    string category = row["category_name"].ToString();
                    string photoFile = row["photo"]?.ToString() ?? "";

                    Image img = LoadImage(photoFile);
                    string info = $"{name}\nОписание: {desc}\nЦена: {price:N2} руб.\nВ наличии: {count} шт.\nКатегория: {category}";
                    int discount = CalculateDiscount(count);
                    string discountText = discount > 0 ? $"-{discount}%" : "Без скидки";

                    resultTable.Rows.Add(article, img, info, discountText);
                }

                dataGridView1.DataSource = resultTable;

                dataGridView1.Columns["Article"].Visible = false;
                dataGridView1.Columns["Фото"].Width = 120;
                dataGridView1.Columns["Фото"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                ((DataGridViewImageColumn)dataGridView1.Columns["Фото"]).ImageLayout = DataGridViewImageCellLayout.Zoom;

                dataGridView1.Columns["Информация"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dataGridView1.Columns["Информация"].DefaultCellStyle.Font = new Font("Arial", 10F);
                dataGridView1.Columns["Информация"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;

                dataGridView1.Columns["Скидка"].Width = 120;
                dataGridView1.Columns["Скидка"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

                dataGridView1.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                dataGridView1.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
                dataGridView1.RowTemplate.Height = 120;

                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    row.Height = 120;
                }

                textBox7.Text = totalRows.ToString();

                decimal totalSum = 0;
                foreach (DataRow row in dt.Rows)
                {
                    totalSum += Convert.ToDecimal(row["price"]) * Convert.ToInt32(row["count"]);
                }
                label12.Text = $"Сумма всех товаров: {totalSum:N2} руб.";

                selectedArticle = 0;
                button1.Enabled = false;
                button2.Enabled = false;

                Pagination(totalRows);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ===== ПАГИНАЦИЯ =====
        private void Pagination(int totalRows)
        {
            for (int j = 0, count = this.Controls.Count; j < count; ++j)
            {
                this.Controls.RemoveByKey("page" + j);
            }

            int size = totalRows / PageSize;
            if (totalRows % PageSize != 0) size += 1;

            if (size == 0) return;

            List<int> pagesToShow = new List<int>();
            if (size <= 5)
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

            int posX = dataGridView1.Left;
            int posY = dataGridView1.Bottom + 10;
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

        private int CalculateDiscount(int count)
        {
            if (count > 1000) return 20;
            if (count > 500) return 15;
            if (count > 200) return 10;
            return 0;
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

            string newName = textBox3.Text.Trim();
            string newDesc = textBox4.Text.Trim();
            int newCount = Convert.ToInt32(textBox6.Text);
            decimal newPrice = Convert.ToDecimal(textBox5.Text);
            int newCatId = Convert.ToInt32(comboBox3.SelectedValue);
            string newPhotoFile = selectedPhotoFile;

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

        // ===== РАБОТА С ФОТО =====
        private void button8_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    selectedPhotoFile = Path.GetFileName(ofd.FileName);

                    string destFolder = Path.Combine(Application.StartupPath, "Recuserse");
                    if (!Directory.Exists(destFolder))
                        Directory.CreateDirectory(destFolder);

                    string destPath = Path.Combine(destFolder, selectedPhotoFile);

                    File.Copy(ofd.FileName, destPath, true);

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

        // ===== ВЫБОР ТОВАРА В ТАБЛИЦЕ =====
        private void dataGridView1_CellClick_1(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridView1.Rows[e.RowIndex];

            if (row.Cells["Article"].Value != null && row.Cells["Article"].Value != DBNull.Value)
            {
                selectedArticle = Convert.ToInt32(row.Cells["Article"].Value);

                var dt = Db.Query("SELECT name_product, descriptions, count, price, photo, Category_id FROM Products WHERE article = @a",
                    new MySqlParameter("@a", selectedArticle));

                if (dt.Rows.Count > 0)
                {
                    DataRow prod = dt.Rows[0];

                    textBox2.Text = selectedArticle.ToString();
                    textBox3.Text = prod["name_product"].ToString();
                    textBox4.Text = prod["descriptions"].ToString();
                    textBox5.Text = prod["price"].ToString();
                    textBox6.Text = prod["count"].ToString();

                    int catId = Convert.ToInt32(prod["Category_id"]);
                    comboBox3.SelectedValue = catId;

                    selectedPhotoFile = prod["photo"]?.ToString() ?? "";
                    LoadPhotoToPictureBox(selectedPhotoFile);

                    oldName = prod["name_product"].ToString();
                    oldDescription = prod["descriptions"].ToString();
                    oldCount = Convert.ToInt32(prod["count"]);
                    oldPrice = Convert.ToDecimal(prod["price"]);
                    oldCategoryId = catId;
                    oldPhotoFile = selectedPhotoFile;

                    button1.Enabled = true;
                    button2.Enabled = true;
                }
            }
        }

        // ===== ЗАГРУЗКА КАРТИНКИ =====
        private void LoadPhotoToPictureBox(string fileName)
        {
            pictureBox1.Image = null;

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

        private Image LoadImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return LoadPlaceholderImage();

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
                catch { return LoadPlaceholderImage(); }
            }
            return LoadPlaceholderImage();
        }

        private Image LoadPlaceholderImage()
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

        // ===== ОБРАБОТЧИКИ ВВОДА =====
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
            if (char.IsControl(e.KeyChar))
                return;

            string ch = e.KeyChar.ToString();
            if (!Regex.IsMatch(ch, @"[А-Яа-яЁё ]"))
            {
                e.Handled = true;
            }
        }

        private void textBox6_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar))
                return;

            if (!char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void textBox3_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar))
                return;

            string ch = e.KeyChar.ToString();
            if (!Regex.IsMatch(ch, @"[А-Яа-яЁёA-Za-z ]"))
            {
                e.Handled = true;
            }
        }

        private void textBox4_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar))
                return;

            string ch = e.KeyChar.ToString();
            if (!Regex.IsMatch(ch, @"[А-Яа-яЁёA-Za-z ]"))
            {
                e.Handled = true;
            }
        }

        private void textBox5_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar))
                return;

            if (!char.IsDigit(e.KeyChar) && e.KeyChar != '.')
            {
                e.Handled = true;
                return;
            }

            TextBox tb = sender as TextBox;
            if (e.KeyChar == '.' && tb.Text.Contains("."))
            {
                e.Handled = true;
            }
        }

        private void textBox1_TextChanged(object sender, EventArgs e) { currentPage = 0; LoadProducts(); }
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e) { currentPage = 0; LoadProducts(); }
        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e) { currentPage = 0; LoadProducts(); }
    }
}