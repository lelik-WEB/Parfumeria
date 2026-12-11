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
            pictureBox3.Visible = false;

            pictureBox1.BorderStyle = BorderStyle.FixedSingle;
            pictureBox1.BackColor = Color.WhiteSmoke;

            // Загружаем пользователей в ComboBox (Задание 02)
            LoadUsers();
            GenerateCaptcha();
            comboBox1.Focus();
        }

        //  ЗАГРУЗКА ПОЛЬЗОВАТЕЛЕЙ В COMBOBOX (Issue #5) 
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

        // Генерация капчи с 5 стилями
        private void GenerateCaptcha()
        {
            var rnd = new Random();

            // Генерируем 4 случайных символа (цифры и латинские буквы)
            string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            char[] captchaArray = new char[4];
            for (int i = 0; i < 4; i++)
            {
                captchaArray[i] = chars[rnd.Next(chars.Length)];
            }
            captchaText = new string(captchaArray);

            int w = pictureBox1.Width > 0 ? pictureBox1.Width : 192;
            int h = pictureBox1.Height > 0 ? pictureBox1.Height : 78;
            var bmp = new Bitmap(w, h);

            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.WhiteSmoke);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                // Выбираем случайный вариант капчи (0-4)
                int style = rnd.Next(0, 5);
                //  графический шум для всех вариантов
                for (int i = 0; i < 15; i++)
                {
                    var pen = new Pen(Color.FromArgb(rnd.Next(120, 200), rnd.Next(120, 200), rnd.Next(120, 200)), 1);
                    g.DrawLine(pen, rnd.Next(w), rnd.Next(h), rnd.Next(w), rnd.Next(h));
                }
                // Рисуем символы в зависимости от стиля
                var font = new Font("Arial", 20, FontStyle.Bold | FontStyle.Italic);
                for (int i = 0; i < captchaText.Length; i++)
                {
                    var brush = new SolidBrush(Color.FromArgb(rnd.Next(0, 100), rnd.Next(0, 100), rnd.Next(0, 120)));
                    float x = 15 + i * (w / 5);
                    float y = h / 2f;
                    var state = g.Save();
                    g.TranslateTransform(x, y);
                    // Стили (5 вариантов)
                    switch (style)
                    {
                        case 0: // поворот
                            g.RotateTransform(rnd.Next(-30, 30));
                            break;
                        case 1: // Наложение с разным размером
                            font = new Font("Arial", rnd.Next(18, 28), FontStyle.Bold);
                            g.RotateTransform(rnd.Next(-15, 15));
                            break;
                        case 2: // Перечеркивание
                            g.RotateTransform(rnd.Next(-40, 40));
                            // Линия перечеркивания
                            g.DrawLine(new Pen(Color.Red, 2), -10, rnd.Next(-10, 10), 20, rnd.Next(-10, 10));
                            break;
                        case 3: // Смещение по вертикали
                            g.TranslateTransform(0, rnd.Next(-15, 15));
                            g.RotateTransform(rnd.Next(-10, 10));
                            break;
                        case 4: //  разброс и поворот
                            g.RotateTransform(rnd.Next(-50, 50));
                            g.TranslateTransform(rnd.Next(-5, 5), rnd.Next(-5, 5));
                            break;
                    }

                    g.DrawString(captchaText[i].ToString(), font, brush, -10, -font.Height / 2f);
                    g.Restore(state);
                }

                // Дополнительный шум (точки) для сложности
                for (int i = 0; i < 50; i++)
                {
                    g.FillEllipse(new SolidBrush(Color.FromArgb(rnd.Next(0, 255), rnd.Next(0, 255), rnd.Next(0, 255))),
                        rnd.Next(w), rnd.Next(h), 2, 2);
                }
            }

            var old = pictureBox1.Image;
            pictureBox1.Image = bmp;
            old?.Dispose();
        }

        // КНОПКА «ВХОД»
        private async void button1_Click(object sender, EventArgs e)
        {
            //  Проверка блокировки 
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

            //  Обязательные поля 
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

            if (failedAttempts >= 1)
            {
                if (string.IsNullOrWhiteSpace(captcha))
                {
                    MessageBox.Show("Введите код с картинки!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBox2.Focus();
                    return;
                }

                // Сравниваем введенный текст с captchaText (без учета регистра)
                if (captcha.ToUpper() != captchaText.ToUpper())
                {
                    MessageBox.Show("Неверный код с картинки!\nПодождите 10 секунд.",
                        "Ошибка CAPTCHA", MessageBoxButtons.OK, MessageBoxIcon.Error);

                    button1.Enabled = false; // Блокируем кнопку
                    blockUntil = DateTime.Now.AddSeconds(10); // Блокировка на 10 секунд

                    textBox2.Clear();
                    GenerateCaptcha(); // Генерируем новую капчу
                    // Ждем 10 секунд асинхронно,
                    await Task.Delay(10000);
                    button1.Enabled = true; // Разблокируем
                    return;
                }
            }

            //  ПРОВЕРКА ADMIN (НЕ В БД) (Issue #6) 
            if (login == "admin" && password == "admin")
            {
                MessageBox.Show("Добро пожаловать, Администратор (по умолчанию)!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);

                Session.UserId = 0;
                Session.Login = "admin";
                Session.FullName = "Администратор (по умолчанию)";
                Session.RoleId = 1;
                Session.RoleName = "Администратор";

                administrator_menu f2 = new administrator_menu();
                f2.ShowDialog();
                this.Close();
                ResetForm();
                return;
            }

            //  ПРОВЕРКА  ПОЛЬЗОВАТЕЛЕЙ (С ХЕШЕМ) (Issue #4) 
            try
            {
                var dt = Db.Query(
                    @"SELECT u.id_User, u.Login, u.Full_Name, u.Role_id, r.roles
                      FROM Users u
                      JOIN Roles r ON r.id_Role = u.Role_id
                      WHERE u.Login = @l AND u.Password = SHA2(@p, 256)",
                    new MySqlParameter("@l", login),
                    new MySqlParameter("@p", password));

                //  Неудача 
                if (dt.Rows.Count == 0)
                {
                    failedAttempts = 1;
                    MessageBox.Show("Вы ввели неверный логин или пароль. Пожалуйста, проверьте ещё раз введенные данные.",
                        "Ошибка авторизации", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    // Показываем элементы капчи
                    pictureBox1.Visible = true;
                    textBox2.Visible = true;
                    label4.Visible = true;
                    pictureBox3.Visible = true;

                    textBox2.Clear();
                    GenerateCaptcha();
                    textBox1.Clear();
                    comboBox1.Focus();
                    return;
                }

                // УСПЕХ 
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
        //смена капчи(заново генерация)
        private void pictureBox3_Click(object sender, EventArgs e)
        {
            GenerateCaptcha();
        }

        private void pictureBox4_Click(object sender, EventArgs e)
        {
            // Если пароль скрыт точками — показываем его, и наоборот
            if (textBox1.PasswordChar == '●')
            {
                textBox1.PasswordChar = '\0'; // '\0' означает "не скрывать"
            }
            else
            {
                textBox1.PasswordChar = '●';
            }
        }
    }
}