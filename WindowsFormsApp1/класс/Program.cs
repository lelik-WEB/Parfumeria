using System;
using System.Configuration;
using System.IO;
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

            // === 1. Проверяем подключение к серверу ===
            string masterConnectionString = $"host={ConfigurationManager.AppSettings["host"]};" +
                                            $"uid={ConfigurationManager.AppSettings["uid"]};" +
                                            $"pwd={ConfigurationManager.AppSettings["pwd"]};";

            try
            {
                using (var conn = new MySqlConnection(masterConnectionString))
                {
                    conn.Open();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к серверу MySQL!\n\n{ex.Message}\n\nПроверьте настройки в SettingsForm.",
                    "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Application.Run(new SettingsForm());
                return;
            }

            // === 2. Проверяем, существует ли база db23 ===
            bool databaseExists = false;
            try
            {
                using (var conn = new MySqlConnection(masterConnectionString))
                {
                    conn.Open();
                    var cmd = new MySqlCommand("SELECT SCHEMA_NAME FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME = 'db23';", conn);
                    databaseExists = cmd.ExecuteScalar() != null;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка проверки базы: " + ex.Message);
                Application.Run(new SettingsForm());
                return;
            }

            if (!databaseExists)
            {
                // === 3. Базы НЕТ — спрашиваем, восстанавливать ли ===
                var result = MessageBox.Show(
                    "База данных db23 не найдена.\n\nВосстановить её из резервной копии (SQL-файла)?\n\n" +
                    "• Да — выберите SQL-файл для восстановления.\n" +
                    "• Нет — будет создана пустая структура БД (с ограничениями по кнопкам).",
                    "База данных отсутствует",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    // 3.1. Восстановление из файла
                    using (var ofd = new OpenFileDialog())
                    {
                        ofd.Filter = "SQL-файлы (*.sql)|*.sql|Все файлы (*.*)|*.*";
                        ofd.Title = "Выберите SQL-файл для восстановления базы";

                        if (ofd.ShowDialog() == DialogResult.OK)
                        {
                            try
                            {
                                string sqlText = File.ReadAllText(ofd.FileName);
                                string connectionString = $"server={ConfigurationManager.AppSettings["host"]};" +
                                                          $"port=3306;" +
                                                          $"user={ConfigurationManager.AppSettings["uid"]};" +
                                                          $"password={ConfigurationManager.AppSettings["pwd"]};" +
                                                          $"charset=utf8;";

                                using (var conn = new MySqlConnection(connectionString))
                                {
                                    conn.Open();
                                    MySqlScript script = new MySqlScript(conn, sqlText);
                                    script.Execute();
                                }

                                MessageBox.Show("База данных успешно восстановлена!", "Успех",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                                Session.IsNewDatabase = false; // Ограничений нет
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show("Ошибка восстановления: " + ex.Message, "Ошибка",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                                // Если не удалось восстановить — создаём пустую структуру
                                DatabaseInitializer.EnsureDatabaseExists();
                                Session.IsNewDatabase = true;
                            }
                        }
                        else
                        {
                            // Пользователь отменил выбор файла — создаём пустую структуру
                            DatabaseInitializer.EnsureDatabaseExists();
                            Session.IsNewDatabase = true;
                        }
                    }
                }
                else
                {
                    // 3.2. Пользователь отказался — создаём пустую структуру
                    DatabaseInitializer.EnsureDatabaseExists();
                    Session.IsNewDatabase = true; // Флаг: база создана, ограничения включены
                }
            }
            else
            {
                // === 4. База ЕСТЬ — ограничений нет ===
                Session.IsNewDatabase = false;
            }

            // === 5. Запускаем форму авторизации ===
            Application.Run(new Form1());
        }
    }
}