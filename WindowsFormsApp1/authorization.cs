using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class Form1 : Form
    {
        // Текст капчи (4 цифры)
        private string captchaText = "";
        // Счётчик неудачных попыток
        private int failedAttempts = 0;
        // Время, до которого вход заблокирован
        private DateTime blockUntil = DateTime.MinValue;

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load_1(object sender, EventArgs e)
        {
            // Пароль скрыт точками
            textBox1.PasswordChar = '●';

            // СКРЫВАЕМ ЭЛЕМЕНТЫ КАПЧИ ПРИ СТАРТЕ
            pictureBox1.Visible = false;
            textBox2.Visible = false;
            label4.Visible = false;

            pictureBox1.BorderStyle = BorderStyle.FixedSingle;
            pictureBox1.BackColor = Color.WhiteSmoke;

            // Загружаем пользователей в ComboBox (Задание 02)
            LoadUsers();

            GenerateCaptcha();
            comboBox1.Focus();
        }

        // === ЗАГРУЗКА ПОЛЬЗОВАТЕЛЕЙ В COMBOBOX (Issue #5) ===
        private void LoadUsers()
        {
            try
            {
                // Получаем ФИО и логины из БД
                var dt = Db.Query("SELECT Login, Full_Name FROM Users ORDER BY Full_Name");

                // Добавляем учетную запись admin (по заданию её нет в БД) (Issue #6)
                DataRow adminRow = dt.NewRow();
                adminRow["Login"] = "admin";
                adminRow["Full_Name"] = "Администратор (по умолчанию)";
                dt.Rows.InsertAt(adminRow, 0); // Вставляем первым

                comboBox1.DisplayMember = "Full_Name"; // Показываем ФИО
                comboBox1.ValueMember = "Login";       // Значение - Логин
                comboBox1.DataSource = dt;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки пользователей: " + ex.Message);
            }
        }

        private void GenerateCaptcha()
        {
            var rnd = new Random();
            captchaText = rnd.Next(1000, 9999).ToString();
            int w = pictureBox1.Width > 0 ? pictureBox1.Width : 192;
            int h = pictureBox1.Height > 0 ? pictureBox1.Height : 78;

            var bmp = new Bitmap(w, h);

            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.WhiteSmoke);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                // Шум — линии
                for (int i = 0; i < 15; i++)
                {
                    var pen = new Pen(Color.FromArgb(
                        rnd.Next(120, 200),
                        rnd.Next(120, 200),
                        rnd.Next(120, 200)), 1);
                    g.DrawLine(pen,
                        rnd.Next(w), rnd.Next(h),
                        rnd.Next(w), rnd.Next(h));
                }

                // Сам текст — каждая цифра повёрнута и смещена
                var font = new Font("Arial", 20, FontStyle.Bold | FontStyle.Italic);
                for (int i = 0; i < captchaText.Length; i++)
                {
                    var brush = new SolidBrush(Color.FromArgb(
                        rnd.Next(0, 100), rnd.Next(0, 100), rnd.Next(0, 120)));

                    float x = 15 + i * (w / 5);
                    float y = h / 2f;

                    var state = g.Save();
                    g.TranslateTransform(x, y);
                    g.RotateTransform(rnd.Next(-20, 20));
                    g.DrawString(captchaText[i].ToString(), font, brush,
                        -10, -font.Height / 2f);
                    g.Restore(state);
                }
            }

            var old = pictureBox1.Image;
            pictureBox1.Image = bmp;
            old?.Dispose();
        }

        // КНОПКА «ВХОД»
        private async void button1_Click(object sender, EventArgs e)
        {
            // ----- 1. Проверка блокировки -----
            if (DateTime.Now < blockUntil)
            {
                int sec = (int)Math.Ceiling((blockUntil - DateTime.Now).TotalSeconds);
                MessageBox.Show($"Вход временно заблокирован.\nПодождите {sec} сек.",
                    "Блокировка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Получаем логин из ComboBox (Задание 02)
            string login = comboBox1.SelectedValue?.ToString();
            string password = textBox1.Text;
            string captcha = textBox2.Text.Trim();

            // ----- 2. Обязательные поля -----
            if (string.IsNullOrEmpty(login))
            {
                MessageBox.Show("Выберите пользователя!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comboBox1.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите пароль!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return;
            }

            // ----- 3. Проверка капчи (только после 1-й неудачной попытки) -----
            if (failedAttempts >= 1)
            {
                if (string.IsNullOrWhiteSpace(captcha))
                {
                    MessageBox.Show("Введите код с картинки!", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBox2.Focus();
                    return;
                }

                if (captcha != captchaText)
                {
                    MessageBox.Show("Неверный код с картинки!\nПодождите 10 секунд.",
                        "Ошибка CAPTCHA", MessageBoxButtons.OK, MessageBoxIcon.Error);

                    button1.Enabled = false;
                    blockUntil = DateTime.Now.AddSeconds(10);

                    textBox2.Clear();
                    GenerateCaptcha();

                    await Task.Delay(10000);

                    button1.Enabled = true;
                    return;
                }
            }

            // === ПРОВЕРКА ADMIN (НЕ В БД) (Issue #6) ===
            if (login == "admin" && password == "admin")
            {
                MessageBox.Show("Добро пожаловать, Администратор (по умолчанию)!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);

                Session.UserId = 0;
                Session.Login = "admin";
                Session.FullName = "Администратор (по умолчанию)";
                Session.RoleId = 1;
                Session.RoleName = "Администратор";

                this.Hide();
                new administrator_menu().ShowDialog();
                this.Show();
                ResetForm();
                return;
            }

            // === ПРОВЕРКА ОБЫЧНЫХ ПОЛЬЗОВАТЕЛЕЙ (С ХЕШЕМ) (Issue #4) ===
            try
            {
                var dt = Db.Query(
                    @"SELECT u.id_User, u.Login, u.Full_Name, u.Role_id, r.roles
                      FROM Users u
                      JOIN Roles r ON r.id_Role = u.Role_id
                      WHERE u.Login = @l AND u.Password = SHA2(@p, 256)",
                    new MySqlParameter("@l", login),
                    new MySqlParameter("@p", password));

                // ----- 5. Неудача -----
                if (dt.Rows.Count == 0)
                {
                    failedAttempts = 1;

                    // Точное сообщение из задания
                    MessageBox.Show("Вы ввели неверный логин или пароль. Пожалуйста, проверьте ещё раз введенные данные.",
                        "Ошибка авторизации", MessageBoxButtons.OK, MessageBoxIcon.Error);

                    // Показываем элементы капчи
                    pictureBox1.Visible = true;
                    textBox2.Visible = true;
                    label4.Visible = true;

                    textBox2.Clear();
                    GenerateCaptcha();
                    textBox1.Clear();
                    comboBox1.Focus();
                    return;
                }

                // ----- 6. УСПЕХ -----
                var row = dt.Rows[0];

                Session.UserId = Convert.ToInt32(row["id_User"]);
                Session.Login = row["Login"].ToString();
                Session.FullName = row["Full_Name"].ToString();
                Session.RoleId = Convert.ToInt32(row["Role_id"]);
                Session.RoleName = row["roles"].ToString();

                MessageBox.Show(
                    $"Добро пожаловать, {Session.FullName}!\nРоль: {Session.RoleName}",
                    "Успешный вход", MessageBoxButtons.OK, MessageBoxIcon.Information);

                this.Hide();

                // Переход по роли
                switch (Session.RoleName.ToLower())
                {
                    case "администратор":
                        new administrator_menu().ShowDialog();
                        break;

                    case "товаровед":
                        new menu_product().ShowDialog();
                        break;

                    case "продавец":
                        new selerr_menu().ShowDialog();
                        break;

                    default:
                        MessageBox.Show("Неизвестная роль: " + Session.RoleName,
                            "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        break;
                }

                this.Show();
                ResetForm();
            }
            catch (MySqlException ex)
            {
                MessageBox.Show("Ошибка подключения к базе данных:\n" + ex.Message,
                    "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Непредвиденная ошибка:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // КНОПКА «ВЫХОД»
        private void button2_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Выйти из программы?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Application.Exit();
            }
        }

        // СБРОС ФОРМЫ
        private void ResetForm()
        {
            textBox1.Clear();
            textBox2.Clear();

            pictureBox1.Visible = false;
            textBox2.Visible = false;
            label4.Visible = false;

            failedAttempts = 0;
            blockUntil = DateTime.MinValue;
            Session.UserId = 0;
            Session.RoleId = 0;
            GenerateCaptcha();
            comboBox1.Focus();
        }
    }
}