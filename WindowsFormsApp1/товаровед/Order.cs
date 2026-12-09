using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Collections.Generic;

namespace WindowsFormsApp1
{
    public partial class Order : Form
    {
        private int selectedOrderId = 0;
        private int currentPage = 0; // Для сохранения активной страницы
        private const int PageSize = 15; // Количество записей на странице

        public Order()
        {
            InitializeComponent();
        }

        private void Order_Load(object sender, EventArgs e)
        {
            label9.Text = Session.FullName;
            label10.Text = Session.RoleName;
            dateTimePicker1.Value = new DateTime(2026, 9, 1);
            dateTimePicker2.Value = new DateTime(2026, 12, 31);
            dataGridView1.RowPrePaint += DataGridView1_RowPrePaint;

            LoadClientsComboBox();
            LoadOrders();
        }

        // ЗАГРУЗКА ДАННЫХ 
        private void LoadOrders()
        {
            try
            {
                string query = @"
            SELECT 
                o.id_Order AS 'Код заказа',
                o.date AS 'Дата',
                c.FIO_clients AS 'Клиент',
                u.Full_Name AS 'Сотрудник',
                s.status AS 'Статус',
                IFNULL(SUM(oc.count * oc.price_per_unit), 0) AS 'Сумма выручки'
            FROM Orders o
            JOIN Clients c ON o.FIO_clients = c.id_clients
            JOIN Users u ON o.User_id = u.id_User
            JOIN Order_Status s ON o.Status_id = s.id_status
            LEFT JOIN Order_Contents oc ON o.id_Order = oc.Order_id
            WHERE 1=1 ";

                var parameters = new List<MySqlParameter>();

                // 1. Поиск
                if (!string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    query += " AND (c.FIO_clients LIKE @search OR u.Full_Name LIKE @search) ";
                    parameters.Add(new MySqlParameter("@search", "%" + textBox1.Text.Trim() + "%"));
                }

                // 2. Даты
                query += " AND o.date >= @dateFrom AND o.date <= @dateTo ";
                parameters.Add(new MySqlParameter("@dateFrom", dateTimePicker1.Value.Date));
                parameters.Add(new MySqlParameter("@dateTo", dateTimePicker2.Value.Date.AddDays(1).AddSeconds(-1)));

                // 3. Статус
                bool checkCancel = checkBox1.Checked;
                bool checkDone = checkBox3.Checked;

                if (checkCancel && !checkDone)
                    query += " AND s.status = 'Отменен' ";
                else if (!checkCancel && checkDone)
                    query += " AND s.status = 'Завершён' ";
                else if (checkCancel && checkDone)
                    query += " AND s.status IN ('Отменен', 'Завершён') ";

                // Группируем и фильтруем пустые заказы
                query += @"
            GROUP BY o.id_Order, o.date, c.FIO_clients, u.Full_Name, s.status
            HAVING COUNT(oc.id_order_contents) > 0
            ORDER BY o.date DESC";

                DataTable dt = Db.Query(query, parameters.ToArray());
                dataGridView1.DataSource = dt;

                if (dataGridView1.Columns.Contains("Код заказа"))
                    dataGridView1.Columns["Код заказа"].Visible = false;

                UpdateStatistics(dt);

                // Пересоздаем пагинацию под новые данные
                Pagination();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке данных: " + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // СОЗДАНИЕ ПАГИНАЦИИ 
        void Pagination()
        {
            // 1. Удаляем старые ссылки
            for (int j = 0, count = this.Controls.Count; j < count; ++j)
            {
                this.Controls.RemoveByKey("page" + j);
            }

            // 2. Считаем количество страниц
            int rowCount = dataGridView1.Rows.Count;
            if (dataGridView1.AllowUserToAddRows && rowCount > 0)
                rowCount--; // Убираем пустую строку NewRow, если она есть

            int size = rowCount / PageSize;
            if (rowCount % PageSize != 0) size += 1;

            if (size == 0) return; // Нет данных — нет пагинации

            LinkLabel[] ll = new LinkLabel[size];

            // Автоматическое позиционирование под таблицей
            int x = dataGridView1.Left;
            int y = dataGridView1.Bottom + 10; // 10 пикселей отступа от таблицы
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

            // Восстанавливаем активную страницу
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

            // Показываем строки текущей страницы
            ShowPage(currentPage, PageSize);
        }

        // ПЕРЕХОД ПО СТРАНИЦАМ
        private void LinkLabel_Click(object sender, EventArgs e)
        {
            // Сброс цвета у всех
            foreach (var ctrl in this.Controls)
            {
                if (ctrl is LinkLabel link)
                {
                    link.LinkBehavior = LinkBehavior.AlwaysUnderline;
                    link.LinkColor = Color.Blue;
                }
            }

            // Убираем подчеркивание и выделяем цветом у выбранной
            LinkLabel l = sender as LinkLabel;
            l.LinkBehavior = LinkBehavior.NeverUnderline;
            l.LinkColor = Color.Coral;

            currentPage = Convert.ToInt32(l.Text) - 1;

            // Сбрасываем выделение, чтобы CurrentRow не осталась на невидимой строке
            dataGridView1.ClearSelection();

            ShowPage(currentPage, PageSize);
        }

        // СКРЫТИЕ/ПОКАЗ СТРОК ДЛЯ НУЖНОЙ СТРАНИЦЫ
        private void ShowPage(int pageIndex, int sizePage)
        {
            // 1. Убираем фокус с ячейки, чтобы DataGridView не ругался
            dataGridView1.CurrentCell = null;

            int countRows = dataGridView1.Rows.Count;
            int start = pageIndex * sizePage;
            int stop = (countRows - start) >= sizePage ? start + sizePage : countRows;

            for (int j = 0; j < countRows; ++j)
            {
                dataGridView1.Rows[j].Visible = (j >= start && j < stop);
            }
        }

        // ОБНОВЛЕНИЕ СТАТИСТИКИ
        private void UpdateStatistics(DataTable dt)
        {
            int count = dt.Rows.Count;
            decimal totalSum = 0;

            foreach (DataRow row in dt.Rows)
            {
                if (row["Сумма выручки"] != DBNull.Value)
                {
                    totalSum += Convert.ToDecimal(row["Сумма выручки"]);
                }
            }
            label6.Text = count.ToString();
            label5.Text = $"{totalSum:N2} руб.";
        }

        private void LoadClientsComboBox()
        {
            try
            {
                DataTable dtClients = Db.Query("SELECT DISTINCT FIO_clients FROM Clients ORDER BY FIO_clients");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке клиентов: " + ex.Message);
            }
        }

        // ВЫБОР ЗАКАЗА В ТАБЛИЦЕ
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dataGridView1.Rows[e.RowIndex];
            if (row.Cells[0].Value != null && row.Cells[0].Value != DBNull.Value)
            {
                selectedOrderId = Convert.ToInt32(row.Cells[0].Value);
            }
        }

        // ПОКРАСКА СТРОК ПО СТАТУСУ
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
                else
                {
                    row.DefaultCellStyle.BackColor = Color.White;
                    row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(51, 153, 255);
                }
            }
        }

        // СОБЫТИЯ ФИЛЬТРОВ (СБРАСЫВАЮТ НА ПЕРВУЮ СТРАНИЦУ)
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e) { currentPage = 0; LoadOrders(); }
        private void dateTimePicker1_ValueChanged(object sender, EventArgs e) { currentPage = 0; LoadOrders(); }
        private void dateTimePicker2_ValueChanged(object sender, EventArgs e) { currentPage = 0; LoadOrders(); }
        private void checkBox1_CheckedChanged(object sender, EventArgs e) { currentPage = 0; LoadOrders(); }
        private void checkBox3_CheckedChanged(object sender, EventArgs e) { currentPage = 0; LoadOrders(); }

        private void button5_Click(object sender, EventArgs e)
        {
            currentPage = 0; // Сброс на первую страницу

            textBox1.Clear();
            dateTimePicker1.Value = new DateTime(2026, 9, 1);
            dateTimePicker2.Value = new DateTime(2026, 12, 31);
            checkBox1.Checked = false;
            checkBox3.Checked = false;

            LoadOrders();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (selectedOrderId == 0)
            {
                MessageBox.Show("Выберите заказ из таблицы!", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Открываем форму деталей с флагом showRevenue = true
            using (var detailsForm = new OrderDetailsForm(selectedOrderId, true))
            {
                detailsForm.ShowDialog();
            }
        }
        private void button4_Click(object sender, EventArgs e)
        {
            this.Hide();
            new menu_product().ShowDialog();
            this.Show();
        }

        // ОТЧЁТ В EXCEL
        private void button6_Click(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count == 0 || dataGridView1.DataSource == null)
            {
                MessageBox.Show("Нет данных для экспорта!", "Внимание",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Excel Files|*.xls";
            sfd.FileName = $"Отчет_Заказы_{DateTime.Now:dd_MM_yyyy}.xls";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    DataTable dt = (DataTable)dataGridView1.DataSource;
                    StringBuilder sb = new StringBuilder();

                    sb.Append("<html><head><meta charset='utf-8'></head><body>");
                    sb.Append("<h2>Отчет по заказам</h2>");
                    sb.Append($"<p>Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}</p>");
                    sb.Append($"<p><b>Количество записей:</b> {label6.Text}</p>");
                    sb.Append($"<p><b>Сумма выручки:</b> {label5.Text}</p><br>");
                    sb.Append("<table border='1' cellspacing='0' cellpadding='5' style='border-collapse: collapse;'>");

                    sb.Append("<tr style='background-color: #f2f2f2; font-weight: bold;'>");
                    foreach (DataGridViewColumn col in dataGridView1.Columns)
                    {
                        if (col.Visible) sb.Append($"<th>{col.HeaderText}</th>");
                    }
                    sb.Append("</tr>");

                    foreach (DataGridViewRow row in dataGridView1.Rows)
                    {
                        if (!row.IsNewRow && row.Visible) // Экспортируем только видимые строки
                        {
                            sb.Append("<tr>");
                            foreach (DataGridViewColumn col in dataGridView1.Columns)
                            {
                                if (col.Visible)
                                {
                                    string cellValue = row.Cells[col.Index].Value?.ToString() ?? "";
                                    sb.Append($"<td>{cellValue}</td>");
                                }
                            }
                            sb.Append("</tr>");
                        }
                    }

                    sb.Append("</table></body></html>");
                    System.IO.File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);

                    MessageBox.Show("Отчет успешно сохранен!", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    if (MessageBox.Show("Открыть файл?", "Отчет",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        System.Diagnostics.Process.Start(sfd.FileName);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при экспорте: " + ex.Message, "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            if (!Regex.IsMatch(ch, @"[А-Яа-яЁё ]"))
            {
                e.Handled = true; // блокируем любой другой символ
            }
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            currentPage = 0; // сбрасываем на первую страницу при поиске
            LoadOrders();    // перезагружаем данные с фильтром
        }
    }
}