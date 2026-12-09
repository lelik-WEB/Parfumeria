using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class order_seller : Form
    {
        private int currentPage = 0;        // текущая страница (0-based)
        private const int PageSize = 5;    // 5 записей на страницу

        public order_seller()
        {
            InitializeComponent();
        }

        private void order_seller_Load(object sender, EventArgs e)
        {
            SetupGrid();
            dataGridView1.RowPrePaint += DataGridView1_RowPrePaint;
            LoadSumFilters();
            LoadOrders();
        }

        private void SetupGrid()
        {
            dataGridView1.BackgroundColor = Color.White;
            dataGridView1.BorderStyle = BorderStyle.FixedSingle;
            dataGridView1.RowHeadersVisible = false;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView1.ReadOnly = true;
            dataGridView1.EnableHeadersVisualStyles = false;

            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft Sans Serif", 9F, FontStyle.Bold);
            dataGridView1.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dataGridView1.ColumnHeadersHeight = 30;
        }

        private void LoadSumFilters()
        {
            comboBox1.SelectedIndexChanged -= comboBox1_SelectedIndexChanged;

            comboBox1.Items.Clear();
            comboBox1.Items.Add("Все суммы");            // 0
            comboBox1.Items.Add("До 5 000 руб.");        // 1
            comboBox1.Items.Add("От 5 000 до 15 000");   // 2
            comboBox1.Items.Add("Свыше 15 000");         // 3

            comboBox1.SelectedIndex = 0;

            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;
        }

        // ===== ЗАГРУЗКА ЗАКАЗОВ (с фильтрацией пустых) =====
        private void LoadOrders()
        {
            try
            {
                // Используем INNER JOIN Order_Contents — только заказы с товарами
                string query = @"
            SELECT 
                o.id_Order AS 'Код',
                o.date AS 'Дата',
                c.FIO_clients AS 'Клиент',
                s.status AS 'Статус',
                SUM(oc.count * oc.price_per_unit) AS 'Сумма'
            FROM Orders o
            JOIN Clients c ON o.FIO_clients = c.id_clients
            JOIN Order_Status s ON o.Status_id = s.id_status
            INNER JOIN Order_Contents oc ON o.id_Order = oc.Order_id -- ключевое изменение
            WHERE 1=1 ";

                var parameters = new List<MySqlParameter>();

                // 1. Поиск по ФИО клиента или номеру заказа
                if (!string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    query += " AND (c.FIO_clients LIKE @s OR o.id_Order LIKE @s) ";
                    parameters.Add(new MySqlParameter("@s", "%" + textBox1.Text.Trim() + "%"));
                }

                // 2. Фильтр по датам
                query += " AND o.date >= @from AND o.date <= @to ";
                parameters.Add(new MySqlParameter("@from", dateTimePicker1.Value.Date));
                parameters.Add(new MySqlParameter("@to", dateTimePicker2.Value.Date.AddDays(1).AddSeconds(-1)));

                // 3. Фильтр по статусу
                bool checkCancel = checkBox1.Checked;
                bool checkDone = checkBox2.Checked;

                if (checkCancel && !checkDone)
                    query += " AND s.status = 'Отменен' ";
                else if (!checkCancel && checkDone)
                    query += " AND s.status = 'Завершён' ";
                else if (checkCancel && checkDone)
                    query += " AND s.status IN ('Отменен', 'Завершён') ";

                // Группируем по заказу
                query += @" 
            GROUP BY o.id_Order, o.date, c.FIO_clients, s.status";

                // 4. Фильтр по сумме (теперь HAVING не нужен для отсечения пустых)
                switch (comboBox1.SelectedIndex)
                {
                    case 1: query += " HAVING SUM(oc.count * oc.price_per_unit) < 5000 "; break;
                    case 2: query += " HAVING SUM(oc.count * oc.price_per_unit) BETWEEN 5000 AND 15000 "; break;
                    case 3: query += " HAVING SUM(oc.count * oc.price_per_unit) > 15000 "; break;
                }

                // Сортируем по дате (новые сверху)
                query += " ORDER BY o.date DESC";

                DataTable dt = Db.Query(query, parameters.ToArray());
                dataGridView1.DataSource = dt;

                // Скрываем колонку ID
                if (dataGridView1.Columns.Contains("Код"))
                    dataGridView1.Columns["Код"].Visible = false;

                // Выравнивание текста
                if (dataGridView1.Columns.Contains("Дата"))
                    dataGridView1.Columns["Дата"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                if (dataGridView1.Columns.Contains("Сумма"))
                    dataGridView1.Columns["Сумма"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                if (dataGridView1.Columns.Contains("Статус"))
                    dataGridView1.Columns["Статус"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

                UpdateStats(dt);
                Pagination();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных: " + ex.Message, "Ошибка", MessageBoxButtons.OK);
            }
        }

        // Обновление статистики (количество записей)
        private void UpdateStats(DataTable dt)
        {
            int count = dt.Rows.Count;
            labelCount.Text = count.ToString();
        }

        // ===== ПАГИНАЦИЯ =====
        void Pagination()
        {
            // Удаляем старые ссылки
            for (int j = 0, count = this.Controls.Count; j < count; ++j)
            {
                this.Controls.RemoveByKey("page" + j);
            }

            // Кол-во страниц
            int rowCount = dataGridView1.Rows.Count;
            if (dataGridView1.AllowUserToAddRows && rowCount > 0)
                rowCount--;

            int size = rowCount / PageSize;
            if (rowCount % PageSize != 0) size += 1;

            if (size == 0) return;

            LinkLabel[] ll = new LinkLabel[size];

            // Автоматическое позиционирование под таблицей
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

            // Выделяем активную страницу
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
            // Сброс цвета у всех ссылок
            foreach (var ctrl in this.Controls)
            {
                if (ctrl is LinkLabel link)
                {
                    link.LinkBehavior = LinkBehavior.AlwaysUnderline;
                    link.LinkColor = Color.Blue;
                }
            }

            // Выделение выбранной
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
        // ===== /ПАГИНАЦИЯ =====

        // ===== СОБЫТИЯ ФИЛЬТРОВ =====
        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            currentPage = 0; // сбрасываем на первую страницу при поиске
            LoadOrders(); // перезагружаем данные с фильтром
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            currentPage = 0;
            LoadOrders();
        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {
            currentPage = 0;
            LoadOrders();
        }

        private void dateTimePicker2_ValueChanged(object sender, EventArgs e)
        {
            currentPage = 0;
            LoadOrders();
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            currentPage = 0;
            LoadOrders();
        }

        private void checkBox2_CheckedChanged(object sender, EventArgs e)
        {
            currentPage = 0;
            LoadOrders();
        }

        // ===== ПРОСМОТР ЗАКАЗА =====
        private void btnView_Click(object sender, EventArgs e)
        {
            // Проверяем, что заказ выбран
            if (dataGridView1.CurrentRow == null)
            {
                MessageBox.Show("Выберите заказ в таблице!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Получаем ID заказа из скрытой колонки "Код"
            var orderId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["Код"].Value);

            // Открываем новую форму с деталями
            using (var detailsForm = new OrderDetailsForm(orderId))
            {
                detailsForm.ShowDialog();
            }
        }
        // ===== СБРОС ФИЛЬТРОВ =====
        private void btnReset_Click(object sender, EventArgs e)
        {
            currentPage = 0;

            // Отписываемся от событий, чтобы избежать лишних перезагрузок
            textBox1.TextChanged -= textBox1_TextChanged;
            comboBox1.SelectedIndexChanged -= comboBox1_SelectedIndexChanged;
            dateTimePicker1.ValueChanged -= dateTimePicker1_ValueChanged;
            dateTimePicker2.ValueChanged -= dateTimePicker2_ValueChanged;
            checkBox1.CheckedChanged -= checkBox1_CheckedChanged;
            checkBox2.CheckedChanged -= checkBox2_CheckedChanged;

            // Сбрасываем фильтры
            textBox1.Clear();
            comboBox1.SelectedIndex = 0;
            dateTimePicker1.Value = new DateTime(2026, 9, 1);
            dateTimePicker2.Value = new DateTime(2026, 12, 31);
            checkBox1.Checked = false;
            checkBox2.Checked = false;

            // Подписываемся обратно
            textBox1.TextChanged += textBox1_TextChanged;
            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;
            dateTimePicker1.ValueChanged += dateTimePicker1_ValueChanged;
            dateTimePicker2.ValueChanged += dateTimePicker2_ValueChanged;
            checkBox1.CheckedChanged += checkBox1_CheckedChanged;
            checkBox2.CheckedChanged += checkBox2_CheckedChanged;

            LoadOrders();
        }

        // ===== ВЫХОД =====
        private void btnExit_Click(object sender, EventArgs e)
        {
            this.Hide();
            new selerr_menu().ShowDialog();
            this.Show();
        }

        // ===== ПОКРАСКА СТРОК ПО СТАТУСУ =====
        private void DataGridView1_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dataGridView1.Rows.Count) return;

            var row = dataGridView1.Rows[e.RowIndex];

            if (dataGridView1.Columns.Contains("Статус") && row.Cells["Статус"].Value != null)
            {
                string status = row.Cells["Статус"].Value.ToString().Trim();

                if (status == "Отменен")
                {
                    row.DefaultCellStyle.BackColor = Color.FromArgb(255, 200, 200);
                    row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 150, 150);
                }
                else if (status == "Завершён")
                {
                    row.DefaultCellStyle.BackColor = Color.FromArgb(200, 255, 200);
                    row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(150, 255, 150);
                }
            }
        }

        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем управляющие клавиши (Backspace, Delete, стрелки)
            if (char.IsControl(e.KeyChar))
                return;

            string ch = e.KeyChar.ToString();

            // Разрешаем только русские буквы и пробел
            if (!System.Text.RegularExpressions.Regex.IsMatch(ch, @"[А-Яа-яЁё ]"))
            {
                e.Handled = true; // блокируем любой другой символ
            }
        }
    }
}