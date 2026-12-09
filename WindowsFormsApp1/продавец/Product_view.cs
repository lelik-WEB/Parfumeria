using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace WindowsFormsApp1
{
    public partial class Product_view : Form
    {
        private int selectedArticle = 0;
        private int currentPage = 0;
        private const int PageSize = 5;

        // Имя файла-заглушки (если фото нет)
        private const string PlaceholderFile = "p1013.png";

        public Product_view()
        {
            InitializeComponent();
        }

        private void Product_view_Load_1(object sender, EventArgs e)
        {
            LoadCategories();
            LoadSortModes();
            LoadProducts();

            // Кнопка "В заказ" изначально скрыта
            button1.Visible = false;

            // Настраиваем таблицу состава (dataGridView3) — только для чтения
            dataGridView3.AllowUserToAddRows = false;
            dataGridView3.AllowUserToDeleteRows = false;
            dataGridView3.ReadOnly = true;
            dataGridView3.RowHeadersVisible = false;
            dataGridView3.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView3.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView3.MultiSelect = false;

            // Очищаем поля при старте
            ClearDetails();
        }

        // Загрузка категорий в ComboBox
        private void LoadCategories()
        {
            comboBox1.SelectedIndexChanged -= comboBox1_SelectedIndexChanged_1;

            var dt = Db.Query("SELECT id_Category, name FROM Categories ORDER BY id_Category");

            DataRow allRow = dt.NewRow();
            allRow["id_Category"] = 0;
            allRow["name"] = "Все категории";
            dt.Rows.InsertAt(allRow, 0);

            comboBox1.DataSource = dt;
            comboBox1.DisplayMember = "name";
            comboBox1.ValueMember = "id_Category";
            comboBox1.SelectedIndex = 0;
            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged_1;
        }

        // Загрузка вариантов сортировки
        private void LoadSortModes()
        {
            comboBox2.SelectedIndexChanged -= comboBox2_SelectedIndexChanged;

            comboBox2.Items.Clear();
            comboBox2.Items.Add("Без сортировки");
            comboBox2.Items.Add("Название (А-Я)");
            comboBox2.Items.Add("Название (Я-А)");
            comboBox2.Items.Add("Остаток (больше сначала)");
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

        // Загрузка товаров в таблицу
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
                case 3: sql += " ORDER BY p.count DESC"; break;
                default: sql += " ORDER BY p.article"; break;
            }

            try
            {
                DataTable dt = Db.Query(sql, parameters.ToArray());
                dataGridView1.DataSource = dt;

                // Скрываем технические колонки
                if (dataGridView1.Columns.Contains("Описание"))
                    dataGridView1.Columns["Описание"].Visible = false;
                if (dataGridView1.Columns.Contains("ФотоФайл"))
                    dataGridView1.Columns["ФотоФайл"].Visible = false;

                // Сбрасываем выбор и пагинацию
                button1.Visible = false;
                selectedArticle = 0;
                ClearDetails();

                Pagination();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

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

        // ===== СОБЫТИЯ ФИЛЬТРОВ =====
        private void textBox1_TextChanged_1(object sender, EventArgs e)
        {
            currentPage = 0;
            LoadProducts();
        }

        private void comboBox1_SelectedIndexChanged_1(object sender, EventArgs e)
        {
            currentPage = 0;
            LoadProducts();
        }

        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            currentPage = 0;
            LoadProducts();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            currentPage = 0;

            textBox1.TextChanged -= textBox1_TextChanged_1;
            comboBox1.SelectedIndexChanged -= comboBox1_SelectedIndexChanged_1;
            comboBox2.SelectedIndexChanged -= comboBox2_SelectedIndexChanged;

            textBox1.Clear();
            comboBox1.SelectedIndex = 0;
            comboBox2.SelectedIndex = 0;

            textBox1.TextChanged += textBox1_TextChanged_1;
            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged_1;
            comboBox2.SelectedIndexChanged += comboBox2_SelectedIndexChanged;

            LoadProducts();
        }

        // ===== КЛИК ПО СТРОКЕ ТАБЛИЦЫ =====
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridView1.Rows[e.RowIndex];

            if (row.Cells["Артикул"].Value != null && row.Cells["Артикул"].Value != DBNull.Value)
            {
                selectedArticle = Convert.ToInt32(row.Cells["Артикул"].Value);
                button1.Visible = true;

                // 1. Загружаем картинку товара
                string photoFile = row.Cells["ФотоФайл"].Value?.ToString() ?? "";
                LoadPhotoToPictureBox(photoFile);

                // 2. Загружаем состав (характеристики)
                LoadProductDetails(selectedArticle, row);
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

        // Заглушка, если фото нет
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

        // ===== ЗАГРУЗКА СОСТАВА (характеристик) =====
        private void LoadProductDetails(int article, DataGridViewRow row)
        {
            try
            {
                // Получаем описание из БД (если оно не загружено в таблицу)
                var dt = Db.Query("SELECT descriptions FROM Products WHERE article = @a",
                    new MySqlParameter("@a", article));

                string description = "Описание отсутствует";
                if (dt.Rows.Count > 0 && dt.Rows[0]["descriptions"] != DBNull.Value)
                {
                    description = dt.Rows[0]["descriptions"].ToString();
                }

                // Формируем таблицу состава
                DataTable infoTable = new DataTable();
                infoTable.Columns.Add("Характеристика", typeof(string));
                infoTable.Columns.Add("Значение", typeof(string));

                infoTable.Rows.Add("Артикул", article.ToString());
                infoTable.Rows.Add("Название", row.Cells["Название"].Value?.ToString());
                infoTable.Rows.Add("Цена", $"{row.Cells["Цена"].Value} руб.");
                infoTable.Rows.Add("Наличие", $"{row.Cells["Кол-во"].Value} шт.");
                infoTable.Rows.Add("Категория", row.Cells["Категория"].Value?.ToString());
                infoTable.Rows.Add("Описание", description);

                dataGridView3.DataSource = infoTable;
                dataGridView3.Columns[0].Width = 120;
                dataGridView3.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки состава: " + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Очистка полей при отсутствии выбора
        private void ClearDetails()
        {
            pictureBox1.Image = null;
            dataGridView3.DataSource = null;
        }

        // ===== ПРАВАЯ КНОПКА МЫШИ (выделение строки) =====
        private void dataGridView1_CellMouseDown_1(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
            {
                dataGridView1.ClearSelection();
                dataGridView1.Rows[e.RowIndex].Selected = true;

                var row = dataGridView1.Rows[e.RowIndex];

                if (row.Cells["Артикул"].Value != null && row.Cells["Артикул"].Value != DBNull.Value)
                {
                    selectedArticle = Convert.ToInt32(row.Cells["Артикул"].Value);
                    button1.Visible = true;

                    string photoFile = row.Cells["ФотоФайл"].Value?.ToString() ?? "";
                    LoadPhotoToPictureBox(photoFile);
                    LoadProductDetails(selectedArticle, row);
                }
            }
        }

        // ===== КНОПКА "В ЗАКАЗ" =====
        private void button1_Click(object sender, EventArgs e)
        {
            if (selectedArticle == 0)
            {
                MessageBox.Show("Выберите товар в таблице!",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DataTable dt = Db.Query(
                    "SELECT count, name_product FROM Products WHERE article=@a",
                    new MySqlParameter("@a", selectedArticle));

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("Товар не найден!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int stock = Convert.ToInt32(dt.Rows[0]["count"]);
                string nameProduct = dt.Rows[0]["name_product"].ToString();

                if (stock <= 0)
                {
                    MessageBox.Show($"Товар «{nameProduct}» отсутствует на складе!",
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                new_order f1 = new new_order();
                f1.Tag = selectedArticle;
                f1.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при открытии формы заказа: " + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            this.Close();
            LoadProducts();
        }

        // ===== КНОПКА "ВЫХОД" =====
        private void button4_Click(object sender, EventArgs e)
        {
            this.Hide();
            new selerr_menu().ShowDialog();
            this.Show();
        }

        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем управляющие клавиши (Backspace, Delete, стрелки и т.д.)
            if (char.IsControl(e.KeyChar))
                return;

            string ch = e.KeyChar.ToString();

            // Разрешаем только русские буквы и цифры 0-9
            if (!System.Text.RegularExpressions.Regex.IsMatch(ch, @"[А-Яа-яЁё0-9]"))
            {
                e.Handled = true; // блокируем любой другой символ
            }
        }
    }
}