using System;
using System.Configuration;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace WindowsFormsApp1
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // === ПРОВЕРКА ПОДКЛЮЧЕНИЯ ===
            string connectionString = $"host={ConfigurationManager.AppSettings["host"]};" +
                                      $"uid={ConfigurationManager.AppSettings["uid"]};" +
                                      $"pwd={ConfigurationManager.AppSettings["pwd"]};" +
                                      $"database={ConfigurationManager.AppSettings["database"]};";

            bool isConnected = false;

            try
            {
                using (var conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    isConnected = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к БД!\n\n{ex.Message}\n\nПерейдите в настройки.",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            if (isConnected)
            {
                // Если подключение успешно — запускаем форму авторизации
                Application.Run(new Form1());
            }
            else
            {
                // Если нет — открываем форму настроек
                Application.Run(new SettingsForm());
            }
        }
    }
}