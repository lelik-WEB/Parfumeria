using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using System.Text.RegularExpressions;

namespace WindowsFormsApp1
{
    public partial class Users : Form
    {
        private int selectedUserId = 0;

        //  ПЕРЕМЕННЫЕ ДЛЯ ПРОВЕРКИ ИЗМЕНЕНИЙ 
        private string oldFio = "";
        private string oldLogin = "";
        private int oldRoleId = 0;

        //  ПАГИНАЦИЯ 
        private int currentPage = 0;
        private const int PageSize = 12; // 15 записей на страницу для красоты
        public Users()
        {
            InitializeComponent();
        }

        //добавление пользователя
        private void button1_Click(object sender, EventArgs e)
        {
            string fio = textBox1.Text.Trim();
            string login = textBox2.Text.Trim();
            string pwd = textBox3.Text;

            if (!ValidateFio(fio, out string err) ||
                !ValidateLogin(login, out err) ||
                !ValidatePassword(pwd, out err))
            {
                MessageBox.Show(err, "Ошибка валидации",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (comboBox1.SelectedValue == null)
            {
                MessageBox.Show("Выберите роль!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Добавить пользователя «{fio}»?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                Db.Execute(
                    @"INSERT INTO Users (Login, Password, Full_Name, Role_id)
                      VALUES (@l, SHA2(@p, 256), @f, @r)",
                    new MySqlParameter("@l", login),
                    new MySqlParameter("@p", pwd),
                    new MySqlParameter("@f", fio),
                    new MySqlParameter("@r", comboBox1.SelectedValue));

                MessageBox.Show("Пользователь добавлен!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                currentPage = 0; // возвращаемся на первую страницу
                ClearFields();
                LoadUsers();
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1062)
                    MessageBox.Show("Такой логин уже существует!",
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    MessageBox.Show("Ошибка БД: " + ex.Message,
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        //редактировать пользователя
        private void button2_Click(object sender, EventArgs e)
        {
            if (selectedUserId == 0)
            {
                MessageBox.Show("Выберите пользователя в таблице!",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string fio = textBox1.Text.Trim();
            string login = textBox2.Text.Trim();
            string pwd = textBox3.Text;

            if (!ValidateFio(fio, out string err) ||
                !ValidateLogin(login, out err))
            {
                MessageBox.Show(err, "Ошибка валидации",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!string.IsNullOrWhiteSpace(pwd) && !ValidatePassword(pwd, out err))
            {
                MessageBox.Show(err, "Ошибка валидации",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool isFioChanged = fio != oldFio;
            bool isLoginChanged = login != oldLogin;
            bool isPasswordChanged = !string.IsNullOrWhiteSpace(pwd);

            int currentRoleId = Convert.ToInt32(comboBox1.SelectedValue);
            bool isRoleChanged = currentRoleId != oldRoleId;

            if (!isFioChanged && !isLoginChanged && !isPasswordChanged && !isRoleChanged)
            {
                MessageBox.Show("Вы не внесли никаких изменений.", "Информация",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show($"Сохранить изменения для «{fio}»?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                if (string.IsNullOrWhiteSpace(pwd))
                {
                    Db.Execute(
                        @"UPDATE Users
                          SET Login=@l, Full_Name=@f, Role_id=@r
                          WHERE id_User=@id",
                        new MySqlParameter("@l", login),
                        new MySqlParameter("@f", fio),
                        new MySqlParameter("@r", comboBox1.SelectedValue),
                        new MySqlParameter("@id", selectedUserId));
                }
                else
                {
                    Db.Execute(
                        @"UPDATE Users
                          SET Login=@l, Full_Name=@f, Role_id=@r, Password=SHA2(@p,256)
                          WHERE id_User=@id",
                        new MySqlParameter("@l", login),
                        new MySqlParameter("@f", fio),
                        new MySqlParameter("@r", comboBox1.SelectedValue),
                        new MySqlParameter("@p", pwd),
                        new MySqlParameter("@id", selectedUserId));
                }

                MessageBox.Show("Изменения сохранены!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadUsers(); // остаёмся на той же странице
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1062)
                    MessageBox.Show("Такой логин уже существует!",
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    MessageBox.Show("Ошибка БД: " + ex.Message,
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        //удалить пользователя
        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedUserId == 0)
            {
                MessageBox.Show("Выберите пользователя в таблице!",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (selectedUserId == Session.UserId)
            {
                MessageBox.Show("Нельзя удалить свою учётную запись!",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string fio = textBox1.Text.Trim();

            if (MessageBox.Show($"Удалить пользователя «{fio}»?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                Db.Execute("DELETE FROM Users WHERE id_User=@id",
                    new MySqlParameter("@id", selectedUserId));

                MessageBox.Show("Пользователь удалён!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Если удалили последнюю строку на последней странице — откатываемся назад
                int rowCount = dataGridView1.Rows.Count - 1;
                if (currentPage > 0 && currentPage * PageSize >= rowCount)
                    currentPage--;

                ClearFields();
                LoadUsers();
            }
            catch (MySqlException)
            {
                MessageBox.Show(
                    "Нельзя удалить: пользователь используется в заказах!",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        //выйти на форму - administrator_menu
        private void button4_Click(object sender, EventArgs e)
        {
            this.Hide();
            new administrator_menu().ShowDialog();
            this.Show();
        }

        private void Users_Load(object sender, EventArgs e)
        {
            label9.Text = Session.FullName;
            label10.Text = Session.RoleName;

            textBox3.PasswordChar = '●';

            dataGridView1.AllowUserToAddRows = false;

            LoadRoles();
            LoadUsers();
        }

        private void LoadRoles()
        {
            var dt = Db.Query("SELECT id_Role, roles FROM Roles ORDER BY id_Role");
            comboBox1.DataSource = dt;
            comboBox1.DisplayMember = "roles";
            comboBox1.ValueMember = "id_Role";
        }

        private void LoadUsers()
        {
            dataGridView1.DataSource = Db.Query(
                @"SELECT u.id_User  AS 'ID',
                         u.Login    AS 'Логин',
                         u.Full_Name AS 'ФИО',
                         r.roles    AS 'Роль'
                  FROM Users u
                  JOIN Roles r ON r.id_Role = u.Role_id
                  ORDER BY u.id_User");

            if (dataGridView1.Columns.Contains("ID"))
                dataGridView1.Columns["ID"].Visible = false;

            label8.Text = dataGridView1.RowCount.ToString();

            // Перестраиваем пагинацию под новые данные
            Pagination();
        }

        // ===== ПАГИНАЦИЯ (Улучшенная) =====
        void Pagination()
        {
            // Удаляем старые ссылки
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
                ll[i].Font = new Font("Microsoft YaHei", 10F, FontStyle.Bold);
                ll[i].Location = new Point(x, y);
                ll[i].Click += new EventHandler(LinkLabel_Click);
                this.Controls.Add(ll[i]);

                x += step;
            }

            if (currentPage >= 0 && currentPage < size)
            {
                ll[currentPage].LinkBehavior = LinkBehavior.NeverUnderline;
                ll[currentPage].LinkColor = Color.Coral; // Выделяем активную страницу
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
            // Сброс цвета у всех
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
        // ===== ПАГИНАЦИЯ =====

        // ===== ВАЛИДАЦИЯ =====
        private bool ValidateFio(string fio, out string err)
        {
            err = "";

            // 15 - 250 символов
            if (fio.Length < 15 || fio.Length > 250)
            {
                err = "ФИО: длина должна быть от 15 до 250 символов.";
                return false;
            }

            // - только русские буквы и пробел (никаких спецсимволов, цифр, точек, дефисов);
            // - строка не может состоять из одних пробелов;
            // - каждое слово начинается с заглавной, слово может быть одной буквой (Иванов И И).
            if (!Regex.IsMatch(fio, @"^[А-ЯЁ][а-яё]*(?:\s[А-ЯЁ][а-яё]*)*$"))
            { 
                err = "ФИО: только русские буквы и пробелы; каждое слово — с заглавной буквы.";
                return false; 
            }
            return true;
        }

        private bool ValidateLogin(string login, out string err)
        {
            err = "";

            // 4 - 25 символов
            if (login.Length < 4 || login.Length > 25)
            {
                err = "Логин: длина должна быть от 4 до 25 символов.";
                return false;
            }

            // Только английские буквы. Цифры и спецсимволы запрещены (по ТЗ).
            if (!Regex.IsMatch(login, @"^[A-Za-z]+$")) 
            { 
                err = "Логин: допускаются только английские буквы."; 
                return false; 
            }
            return true;
        }

        private bool ValidatePassword(string pwd, out string err)
        {
            err = "";

            // 6 - 20 символов
            if (pwd.Length < 6 || pwd.Length > 20)
            {
                err = "Пароль: длина должна быть от 6 до 20 символов.";
                return false;
            }

            // Разрешённый алфавит: английские буквы, цифры и спецсимволы / % $.
            // Спецсимвол НЕ обязателен — ТЗ говорит «может содержать», а не «должен».
            if (!Regex.IsMatch(pwd, @"^[A-Za-z0-9/%$]+$"))
            {
                err = "Пароль: допускаются только английские буквы, цифры и спецсимволы (/,%,$).";
                return false;
            }

            return true;
        }
        //  ВАЛИДАЦИЯ 

        private void ClearFields()
        {
            textBox1.Clear();
            textBox2.Clear();
            textBox3.Clear();
            selectedUserId = 0;
            oldFio = "";
            oldLogin = "";
            oldRoleId = 0;
            textBox1.Focus();
        }

       


        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridView1.Rows[e.RowIndex];

            if (row.Cells[0].Value == null || row.Cells[0].Value == DBNull.Value) return;

            selectedUserId = Convert.ToInt32(row.Cells[0].Value);

            oldLogin = row.Cells[1].Value?.ToString() ?? "";
            oldFio = row.Cells[2].Value?.ToString() ?? "";

            textBox2.Text = oldLogin;
            textBox1.Text = oldFio;

            string roleName = row.Cells[3].Value?.ToString() ?? "";
            comboBox1.SelectedIndex = -1;
            for (int i = 0; i < comboBox1.Items.Count; i++)
            {
                DataRowView drv = comboBox1.Items[i] as DataRowView;
                if (drv != null && drv["roles"].ToString() == roleName)
                {
                    comboBox1.SelectedIndex = i;
                    oldRoleId = Convert.ToInt32(drv["id_Role"]);
                    break;
                }
            }

            textBox3.Clear();
        }

        private void dataGridView1_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dataGridView1.Columns[e.ColumnIndex].Name == "ФИО" && e.Value != null)
            {
                string fullFio = e.Value.ToString().Trim();
                string[] parts = fullFio.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length >= 3)
                {
                    e.Value = $"{parts[0]} {parts[1][0]}.{parts[2][0]}.";
                    e.FormattingApplied = true;
                }
                else if (parts.Length == 2)
                {
                    e.Value = $"{parts[0]} {parts[1][0]}.";
                    e.FormattingApplied = true;
                }
                else if (parts.Length == 1)
                {
                    e.Value = parts[0];
                    e.FormattingApplied = true;
                }
            }
        }

        private void textBox1_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text)) 
                return; 
            string[] words = textBox1.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++) 
            {
                if (words[i].Length > 0) 
                {
                    words[i] = char.ToUpper(words[i][0]) + words[i].Substring(1).ToLower();
                } 
            }
            textBox1.Text = string.Join(" ", words);
            // Поставить курсор в конец текста после изменения
            textBox1.SelectionStart = textBox1.Text.Length;
        }

        // ФИО: только русские буквы и пробел
        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar)) return;
            string ch = e.KeyChar.ToString();
            if (!Regex.IsMatch(ch, @"[А-Яа-яЁё ]")) e.Handled = true;
        }

        // Логин: английские буквы и цифры
        private void textBox2_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar)) return;
            string ch = e.KeyChar.ToString();
            // Разрешаем латиницу и цифры 0-9
            if (!Regex.IsMatch(ch, @"[A-Za-z0-9]"))
                e.Handled = true;
        }

        // Пароль: английские буквы, цифры и спецсимволы / % $
        private void textBox3_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar)) return;
            string ch = e.KeyChar.ToString();
            if (!Regex.IsMatch(ch, @"[A-Za-z0-9/%$]")) e.Handled = true;
        }
    }
}