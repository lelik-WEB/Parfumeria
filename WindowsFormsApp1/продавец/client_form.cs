using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Linq;
using MySql.Data.MySqlClient;

namespace WindowsFormsApp1
{
    public partial class client_form : Form
    {
        private int selectedClientId = 0;
        public int SelectedClientId { get { return selectedClientId; } }
        public string SelectedClientName { get; private set; }
        public string SelectedClientPhone { get; private set; }

        // Переменные для проверки изменений
        private string oldFio = "";
        private string oldPhone = "";

        public client_form()
        {
            InitializeComponent();
        }

        private void client_form_Load(object sender, EventArgs e)
        {
            if (label9 != null) label9.Text = Session.FullName;
            if (label10 != null) label10.Text = Session.RoleName;

            MaskPhone.Mask = "+7-000-000-00-00";
            MaskPhone.TextMaskFormat = MaskFormat.IncludePromptAndLiterals;

            MaskFio.KeyPress += MaskFio_KeyPress;

            LoadClients();
        }

        private void MaskFio_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsLetter(e.KeyChar) && e.KeyChar != ' ' && e.KeyChar != '-')
            {
                e.Handled = true;
            }

            if ((e.KeyChar >= 'A' && e.KeyChar <= 'Z') || (e.KeyChar >= 'a' && e.KeyChar <= 'z'))
            {
                e.Handled = true;
            }
        }

        // ЗАГРУЗКА ДАННЫХ
        private void LoadClients()
        {
            try
            {
                string query = "SELECT id_clients AS 'ID', FIO_clients AS 'ФИО', mobila_clients AS 'Телефон_Ориг' FROM Clients WHERE 1=1";
                var parameters = new List<MySqlParameter>();

                if (!string.IsNullOrWhiteSpace(MaskFio.Text))
                {
                    query += " AND (FIO_clients LIKE @search OR mobila_clients LIKE @search)";
                    parameters.Add(new MySqlParameter("@search", "%" + MaskFio.Text.Trim() + "%"));
                }

                query += " ORDER BY FIO_clients";

                DataTable dt = Db.Query(query, parameters.ToArray());
                dataGridView1.DataSource = dt;

                if (dataGridView1.Columns.Contains("ID"))
                    dataGridView1.Columns["ID"].Visible = false;

                if (label8 != null) label8.Text = dt.Rows.Count.ToString();
                if (label2 != null) label2.Text = dt.Rows.Count.ToString();

                selectedClientId = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки: " + ex.Message);
            }
        }

        // ВЫБОР ИЗ ТАБЛИЦЫ
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridView1.Rows[e.RowIndex];
            if (row.Cells["ID"].Value == null || row.Cells["ID"].Value == DBNull.Value) return;

            selectedClientId = Convert.ToInt32(row.Cells["ID"].Value);

            SelectedClientName = row.Cells["ФИО"].Value?.ToString();

            string originalPhone = row.Cells["Телефон_Ориг"].Value?.ToString();
            SelectedClientPhone = originalPhone;

            oldFio = SelectedClientName;
            oldPhone = originalPhone;

            MaskFio.Text = SelectedClientName;

            string digits = new string((originalPhone ?? "").Where(char.IsDigit).ToArray());
            if (digits.Length == 11)
            {
                MaskPhone.Text = $"+7-{digits.Substring(1, 3)}-{digits.Substring(4, 3)}-{digits.Substring(7, 2)}-{digits.Substring(9, 2)}";
            }
            else
            {
                MaskPhone.Text = originalPhone;
            }
        }
        private string NormalizeFio(string fio)
        {
            if (string.IsNullOrWhiteSpace(fio))
                return "";

            // Разбиваем на слова, убираем лишние пробелы
            var words = fio.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < words.Length; i++)
            {
                string word = words[i];
                if (word.Length > 0)
                {
                    // Первая буква — заглавная, остальные — строчные
                    words[i] = char.ToUpper(word[0]) +
                               word.Substring(1).ToLower();
                }
            }

            return string.Join(" ", words);
        }

        // ДОБАВЛЕНИЕ
        private void button1_Click(object sender, EventArgs e)
        {
            string fio = NormalizeFio(MaskFio.Text.Trim());
            string phone = MaskPhone.Text.Trim();

            if (!Regex.IsMatch(fio, @"^[А-Яа-яЁё\s\-]+$") || fio.Length < 15 || fio.Length > 100)
            {
                MessageBox.Show("ФИО должно содержать только русские буквы и быть от 15 до 100 символов!", "Ошибка");
                return;
            }

            string cleanPhone = Regex.Replace(phone, @"[^\d]", "");

            if (cleanPhone.Length != 11)
            {
                MessageBox.Show("Телефон должен содержать ровно 11 цифр (например, 79161234501)!", "Ошибка");
                return;
            }

            try
            {
                var checkPhone = Db.Query("SELECT id_clients FROM Clients WHERE mobila_clients = @phone",
                    new MySqlParameter("@phone", cleanPhone));

                if (checkPhone.Rows.Count > 0)
                {
                    MessageBox.Show("Клиент с таким телефоном уже существует в базе!", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Db.Execute("INSERT INTO Clients (FIO_clients, mobila_clients) VALUES (@fio, @phone)",
                    new MySqlParameter("@fio", fio),
                    new MySqlParameter("@phone", cleanPhone));

                MessageBox.Show("Клиент добавлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ClearFields();
                LoadClients();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка БД: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // РЕДАКТИРОВАНИЕ
        private void button2_Click(object sender, EventArgs e)
        {
            if (selectedClientId == 0)
            {
                MessageBox.Show("Выберите клиента в таблице!", "Ошибка");
                return;
            }

            string fio = NormalizeFio(MaskFio.Text.Trim());
            string phone = MaskPhone.Text.Trim();

            if (!Regex.IsMatch(fio, @"^[А-Яа-яЁё\s\-]+$") || fio.Length < 15 || fio.Length > 100)
            {
                MessageBox.Show("ФИО должно содержать только русские буквы и быть от 15 до 100 символов!", "Ошибка");
                return;
            }

            string cleanPhone = Regex.Replace(phone, @"[^\d]", "");

            if (cleanPhone.Length != 11)
            {
                MessageBox.Show("Телефон должен содержать ровно 11 цифр (например, 79161234501)!", "Ошибка");
                return;
            }

            if (fio == oldFio && cleanPhone == oldPhone)
            {
                MessageBox.Show("Вы не внесли никаких изменений.", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                var checkPhone = Db.Query("SELECT id_clients FROM Clients WHERE mobila_clients = @phone AND id_clients != @id",
                    new MySqlParameter("@phone", cleanPhone),
                    new MySqlParameter("@id", selectedClientId));

                if (checkPhone.Rows.Count > 0)
                {
                    MessageBox.Show("Клиент с таким телефоном уже существует в базе!", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Db.Execute("UPDATE Clients SET FIO_clients = @fio, mobila_clients = @phone WHERE id_clients = @id",
                    new MySqlParameter("@fio", fio),
                    new MySqlParameter("@phone", cleanPhone),
                    new MySqlParameter("@id", selectedClientId));

                MessageBox.Show("Данные обновлены!", "Успех");

                ClearFields();
                LoadClients();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message, "Ошибка");
            }
        }

        // УДАЛЕНИЕ
        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedClientId == 0)
            {
                MessageBox.Show("Выберите клиента в таблице!", "Ошибка");
                return;
            }

            if (MessageBox.Show("Удалить клиента?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    Db.Execute("DELETE FROM Clients WHERE id_clients = @id", new MySqlParameter("@id", selectedClientId));
                    MessageBox.Show("Клиент удален!", "Успех");

                    ClearFields();
                    LoadClients();
                }
                catch (Exception)
                {
                    MessageBox.Show("Нельзя удалить клиента, так как у него есть заказы!", "Ошибка");
                }
            }
        }

        // ДОБАВЛЕНИЕ В ЗАКАЗ
        private void button5_Click(object sender, EventArgs e) => AddToOrderAndClose();

        private void AddToOrderAndClose()
        {
            if (selectedClientId == 0)
            {
                MessageBox.Show("Выберите клиента в таблице!", "Ошибка");
                return;
            }

            string fullPhone = MaskPhone.Text.Trim();
            SelectedClientPhone = Regex.Replace(fullPhone, @"[^\d]", "");
            SelectedClientName = MaskFio.Text.Trim();

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (this.Modal)
            {
                this.DialogResult = DialogResult.Cancel;
            }
            this.Close();
        }

        private void ClearFields()
        {
            MaskFio.Clear();
            MaskPhone.Clear();
            selectedClientId = 0;
            oldFio = "";
            oldPhone = "";
            SelectedClientName = null;
            SelectedClientPhone = null;
            MaskFio.Focus();
        }

        // МАСКИРОВКА В ТАБЛИЦЕ
        private void dataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dataGridView1.Columns[e.ColumnIndex].Name == "ФИО" && e.Value != null)
            {
                string fullFio = e.Value.ToString().Trim();
                string[] parts = fullFio.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length == 3)
                {
                    e.Value = $"{parts[0]} {parts[1][0]}.{parts[2][0]}.";
                    e.FormattingApplied = true;
                }
                else if (parts.Length == 2)
                {
                    e.Value = $"{parts[0]} {parts[1][0]}.";
                    e.FormattingApplied = true;
                }
            }

            if (dataGridView1.Columns[e.ColumnIndex].Name == "Телефон_Ориг" && e.Value != null)
            {
                string originalPhone = e.Value.ToString();
                string digits = new string(originalPhone.Where(char.IsDigit).ToArray());

                if (digits.Length >= 10)
                {
                    string d = digits.Length == 11 ? digits.Substring(1) : digits;
                    string lastFour = d.Substring(d.Length - 4);

                    e.Value = $"+7-***-***-{lastFour.Substring(0, 2)}-{lastFour.Substring(2, 2)}";
                    e.FormattingApplied = true;
                }
            }
        }

        private void MaskFio_KeyPress_1(object sender, KeyPressEventArgs e)
        {
            // Разрешаем управляющие клавиши (Backspace, Delete, стрелки и т.д.)
            if (char.IsControl(e.KeyChar)) 
                return; string ch = e.KeyChar.ToString();
            // Разрешаем только русские буквы и пробел
            if (!Regex.IsMatch(ch, @"[А-Яа-яЁё ]"))
            {
                e.Handled = true; // блокируем любой другой символ
            }
        }

        private void MaskPhone_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем управляющие клавиши (Backspace, Delete, стрелки и т.д.)
            if (char.IsControl(e.KeyChar))
                return;

            // Разрешаем только цифры 0-9
            if (!char.IsDigit(e.KeyChar))
            {
                e.Handled = true; // блокируем любой другой символ
            }
        }
    }
}