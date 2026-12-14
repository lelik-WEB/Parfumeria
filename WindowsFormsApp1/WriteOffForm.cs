using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using System.Text;

namespace WindowsFormsApp1
{
    public partial class WriteOffForm : Form
    {
        private DataTable writeOffTable;
        private ToolStripMenuItem удалитьСтрокуToolStripMenuItem;

        public WriteOffForm()
        {
            InitializeComponent();
            LoadProducts();
            LoadReasons();
            InitContextMenu();
            InitTable();
        }

        private void InitContextMenu()
        {
            contextMenuStrip1.Items.Clear();

            удалитьСтрокуToolStripMenuItem = new ToolStripMenuItem("Удалить строку");
            удалитьСтрокуToolStripMenuItem.Click += удалитьСтрокуToolStripMenuItem_Click;
            contextMenuStrip1.Items.Add(удалитьСтрокуToolStripMenuItem);

            dataGridViewItems.ContextMenuStrip = contextMenuStrip1;
            dataGridViewItems.CellMouseDown += dataGridViewItems_CellMouseDown;
        }

        private void dataGridViewItems_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
            {
                dataGridViewItems.ClearSelection();
                dataGridViewItems.Rows[e.RowIndex].Selected = true;
            }
        }

        private void удалитьСтрокуToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (dataGridViewItems.SelectedRows.Count == 0)
                return;

            foreach (DataGridViewRow row in dataGridViewItems.SelectedRows)
            {
                if (row.DataBoundItem is DataRowView drv)
                    drv.Row.Delete();
            }
            writeOffTable.AcceptChanges();
            UpdateTotal();
        }

        private void LoadProducts()
        {
            try
            {
                var dt = Db.Query("SELECT article, name_product FROM Products WHERE count > 0 ORDER BY name_product");
                comboBoxProduct.DisplayMember = "name_product";
                comboBoxProduct.ValueMember = "article";
                comboBoxProduct.DataSource = dt;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message);
            }
        }

        private void LoadReasons()
        {
            comboBoxReason.Items.Clear();
            comboBoxReason.Items.Add("Брак");
            comboBoxReason.Items.Add("Истек срок годности");
            comboBoxReason.Items.Add("Повреждение упаковки");
            comboBoxReason.Items.Add("Потеря товарного вида");
            comboBoxReason.Items.Add("Другое");
            comboBoxReason.SelectedIndex = 0;
        }

        private void InitTable()
        {
            writeOffTable = new DataTable();
            writeOffTable.Columns.Add("Article", typeof(int));
            writeOffTable.Columns.Add("Name", typeof(string));
            writeOffTable.Columns.Add("Quantity", typeof(int));
            writeOffTable.Columns.Add("Reason", typeof(string));
            writeOffTable.Columns.Add("Price", typeof(decimal));
            writeOffTable.Columns.Add("Sum", typeof(decimal));

            dataGridViewItems.DataSource = writeOffTable;
            dataGridViewItems.Columns["Article"].Visible = false;
            dataGridViewItems.Columns["Name"].HeaderText = "Товар";
            dataGridViewItems.Columns["Quantity"].HeaderText = "Кол-во";
            dataGridViewItems.Columns["Reason"].HeaderText = "Причина";
            dataGridViewItems.Columns["Price"].HeaderText = "Цена";
            dataGridViewItems.Columns["Sum"].HeaderText = "Сумма";

            UpdateTotal();
        }

        private void UpdateTotal()
        {
            decimal total = 0;
            foreach (DataRow row in writeOffTable.Rows)
                total += Convert.ToDecimal(row["Sum"]);
            labelTotal.Text = $"Итого: {total:N2} руб.";
        }

        private void buttonAdd_Click(object sender, EventArgs e)
        {
            if (comboBoxProduct.SelectedValue == null)
            {
                MessageBox.Show("Выберите товар!", "Ошибка");
                return;
            }

            int article = Convert.ToInt32(comboBoxProduct.SelectedValue);
            string name = comboBoxProduct.Text;

            if (!int.TryParse(textBoxQuantity.Text.Trim(), out int quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите корректное количество (больше 0)!", "Ошибка");
                return;
            }

            var dtStock = Db.Query("SELECT count, price FROM Products WHERE article=@a",
                new MySqlParameter("@a", article));
            if (dtStock.Rows.Count == 0) return;

            int stock = Convert.ToInt32(dtStock.Rows[0]["count"]);
            decimal price = Convert.ToDecimal(dtStock.Rows[0]["price"]);

            if (quantity > stock)
            {
                MessageBox.Show($"На складе осталось только {stock} шт.", "Ошибка");
                return;
            }

            string reason = comboBoxReason.Text;
            decimal sum = quantity * price;

            writeOffTable.Rows.Add(article, name, quantity, reason, price, sum);
            UpdateTotal();
            textBoxQuantity.Clear();
        }

        private void buttonWriteOff_Click(object sender, EventArgs e)
        {
            if (writeOffTable.Rows.Count == 0)
            {
                MessageBox.Show("Список списания пуст!", "Ошибка");
                return;
            }

            if (MessageBox.Show("Вы уверены, что хотите списать товары?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            // 1. Сначала акт — если он упадёт, в БД ничего не уйдёт.
            string actPath = null;
            try
            {
                actPath = GenerateAct();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось создать акт: " + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 2. Запись в БД. Без ручного MySqlConnection — только Db.Execute.
            //    Каждый вызов — отдельная транзакция, поэтому порядок:
            //    сначала UPDATE (остаток), потом INSERT (история).
            //    Если UPDATE упадёт — INSERT не выполнится, остаток не тронут.
            try
            {
                foreach (DataRow row in writeOffTable.Rows)
                {
                    int article = Convert.ToInt32(row["Article"]);
                    int quantity = Convert.ToInt32(row["Quantity"]);
                    string reason = row["Reason"].ToString();
                    decimal sum = Convert.ToDecimal(row["Sum"]);

                    // Атомарный UPDATE: не даёт уйти в минус (CHECK (count >= 0) — страховка)
                    int updated = Db.Execute(
                        "UPDATE Products SET count = count - @qty WHERE article = @prod AND count >= @qty",
                        new MySqlParameter("@qty", quantity),
                        new MySqlParameter("@prod", article));

                    if (updated == 0)
                        throw new Exception(
                            $"Товар с артикулом {article}: на складе не хватает (уже списано другим пользователем).");

                    // INSERT по реальной схеме WriteOffs (без TotalSum и User_id)
                    Db.Execute(
                        @"INSERT INTO WriteOffs (product_article, quantity, reason, writeoff_date)
                          VALUES (@prod, @qty, @reason, CURDATE())",
                        new MySqlParameter("@prod", article),
                        new MySqlParameter("@qty", quantity),
                        new MySqlParameter("@reason", reason));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка оформления: " + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return; // не чистим таблицу — можно исправить и повторить
            }

            // 3. Только после всех Db.Execute — «Успех» и очистка.
            MessageBox.Show("Списание успешно оформлено!", "Успех",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            writeOffTable.Rows.Clear();
            UpdateTotal();
            LoadProducts();

            // 4. Акт уже создан (п.1) — открываем только на машине с оболочкой.
            if (actPath != null && Environment.UserInteractive)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(actPath)
                    { UseShellExecute = true });
                }
                catch { /* файл сохранён — открыть можно вручную */ }
            }
        }

        private string GenerateAct()
        {
            string fileName = $"Акт_списания_{DateTime.Now:dd_MM_yyyy_HH_mm}.doc";
            string folderPath = Path.Combine(Application.StartupPath, "Списания");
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

            sb.Append("<div class='header'>АКТ О СПИСАНИИ ТОВАРОВ</div>");
            sb.Append($"<p><b>Дата:</b> {DateTime.Now:dd.MM.yyyy HH:mm}</p>");
            sb.Append($"<p><b>Сотрудник:</b> {Session.FullName}</p>");

            sb.Append("<table>");
            sb.Append("<tr><th>№</th><th>Товар</th><th>Кол-во</th><th>Причина</th><th>Цена</th><th>Сумма</th></tr>");

            int index = 1;
            decimal total = 0;
            foreach (DataRow row in writeOffTable.Rows)
            {
                string name = row["Name"].ToString();
                int qty = Convert.ToInt32(row["Quantity"]);
                string reason = row["Reason"].ToString();
                decimal price = Convert.ToDecimal(row["Price"]);
                decimal sum = Convert.ToDecimal(row["Sum"]);
                total += sum;

                sb.Append($"<tr><td>{index}</td><td>{name}</td><td>{qty}</td><td>{reason}</td><td>{price:N2} руб.</td><td>{sum:N2} руб.</td></tr>");
                index++;
            }
            sb.Append("</table>");

            sb.Append("<div class='footer'>");
            sb.Append($"<p>ИТОГО СПИСАНО НА СУММУ: {total:N2} руб.</p>");
            sb.Append("</div>");
            sb.Append("<br><br><p>Подпись сотрудника: _________________</p>");
            sb.Append("</body></html>");

            File.WriteAllText(fullPath, sb.ToString(), Encoding.UTF8);
            return fullPath;
        }

        private void buttonClose_Click(object sender, EventArgs e)
        {
            selerr_menu f1 = new selerr_menu();
            f1.ShowDialog();
            this.Close();
        }
    }
}