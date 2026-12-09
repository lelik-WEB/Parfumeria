using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace WindowsFormsApp1
{
    public partial class Product_view : Form
    {
        private int currentPage = 0;
        private const int PageSize = 3;
        private const string PlaceholderFile = "p1013.png";
        private int selectedArticle = 0;
        private int totalRows = 0;

        public Product_view()
        {
            InitializeComponent();
        }

        private void Product_view_Load_1(object sender, EventArgs e)
        {
            LoadCategories();
            LoadSortModes();
            LoadProducts();
            dataGridView1.RowHeadersVisible = false;
            button1.Visible = false;
        }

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

            // 1. Считаем общее количество
            string countSql = "SELECT COUNT(*) " + baseSql;
            totalRows = Convert.ToInt32(Db.Query(countSql, parameters.ToArray()).Rows[0][0]);

            // 2. Сортировка
            string orderBy = "ORDER BY p.article";
            switch (comboBox2.SelectedIndex)
            {
                case 1: orderBy = "ORDER BY p.name_product ASC"; break;
                case 2: orderBy = "ORDER BY p.name_product DESC"; break;
                case 3: orderBy = "ORDER BY p.count DESC"; break;
            }

            // 3. Данные с LIMIT и OFFSET
            string dataSql = "SELECT p.article, p.name_product, p.descriptions, p.count, p.price, p.photo "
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
                    string photoFile = row["photo"]?.ToString() ?? "";

                    Image img = LoadImage(photoFile);
                    string info = $"{name}\nОписание: {desc}\nЦена: {price:N2} руб.\nВ наличии: {count} шт.";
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

                selectedArticle = 0;
                button1.Visible = false;

                Pagination();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ===== ПАГИНАЦИЯ (1 2 3 ... N) =====
        void Pagination()
        {
            // Удаляем старые ссылки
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
        // ===== /ПАГИНАЦИЯ =====

        private int CalculateDiscount(int count)
        {
            if (count > 1000) return 20;
            if (count > 500) return 15;
            if (count > 200) return 10;
            return 0;
        }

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

        private void textBox1_TextChanged_1(object sender, EventArgs e) { currentPage = 0; LoadProducts(); }
        private void comboBox1_SelectedIndexChanged_1(object sender, EventArgs e) { currentPage = 0; LoadProducts(); }
        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e) { currentPage = 0; LoadProducts(); }

        private void button5_Click(object sender, EventArgs e)
        {
            textBox1.Clear();
            comboBox1.SelectedIndex = 0;
            comboBox2.SelectedIndex = 0;
            currentPage = 0;
            LoadProducts();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            this.Hide();
            new selerr_menu().ShowDialog();
            this.Show();
        }

        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar)) return;
            string ch = e.KeyChar.ToString();
            if (!System.Text.RegularExpressions.Regex.IsMatch(ch, @"[А-Яа-яЁё0-9]"))
            {
                e.Handled = true;
            }
        }

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridView1.Rows[e.RowIndex];
            if (row.Cells["Article"].Value != null && row.Cells["Article"].Value != DBNull.Value)
            {
                selectedArticle = Convert.ToInt32(row.Cells["Article"].Value);
                button1.Visible = true;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (selectedArticle == 0)
            {
                MessageBox.Show("Выберите товар в таблице!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                    MessageBox.Show($"Товар «{nameProduct}» отсутствует на складе!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                new_order f1 = new new_order();
                f1.Tag = selectedArticle;
                f1.ShowDialog(this);

                LoadProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при открытии формы заказа: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}