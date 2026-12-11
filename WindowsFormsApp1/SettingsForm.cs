using System;
using System.Configuration;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class SettingsForm : Form
    {
        public SettingsForm()
        {
            InitializeComponent();
        }

        // Загрузка формы: заполняем поля текущими настройками из App.config
        private void SettingsForm_Load(object sender, EventArgs e)
        {
            textBox1.Text = ConfigurationManager.AppSettings["host"];
            // textBox2 (база данных) — УДАЛЁН, так как база всегда db23
            textBox3.Text = ConfigurationManager.AppSettings["uid"];
            textBox4.Text = ConfigurationManager.AppSettings["pwd"];

            // Скрываем пароль точками
            textBox4.PasswordChar = '●';
        }

        // Кнопка "Сохранить настройки подключения"
        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // Открываем конфигурацию
                Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

                // Записываем значения из полей (база фиксирована — db23)
                config.AppSettings.Settings["host"].Value = textBox1.Text.Trim();
                config.AppSettings.Settings["database"].Value = "db23"; // фиксированное значение
                config.AppSettings.Settings["uid"].Value = textBox3.Text.Trim();
                config.AppSettings.Settings["pwd"].Value = textBox4.Text.Trim();

                // Сохраняем
                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");

                MessageBox.Show("Настройки сохранены! Программа будет перезапущена.", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Перезапускаем программу, чтобы применились новые настройки
                Application.Restart();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения настроек: " + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Кнопка "Выход"
        private void button2_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            // Если пароль скрыт точками — показываем его, и наоборот
            if (textBox4.PasswordChar == '●')
            {
                textBox4.PasswordChar = '\0'; // '\0' означает "не скрывать"
            }
            else
            {
                textBox4.PasswordChar = '●';
            }
        }
    }
}