using System;
using System.Collections.Generic;
using System.Data;
using System.Configuration;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using System.IO;

namespace WindowsFormsApp1
{
    public partial class special_opportunities : Form
    {
        // Отображаемое имя в ComboBox -> Реальное имя таблицы в БД
        private readonly Dictionary<string, string> tables = new Dictionary<string, string>
        {
            { "Категории", "Categories" },
            { "Роли", "Roles" },
            { "Статус заказа", "Order_Status" },
            { "Пользователи", "Users" },
            { "Клиенты", "Clients" },
            { "Товары", "Products" },
            { "Заказы", "Orders" },
            { "Оформление заказа", "Order_Contents" }
        };

        // Статистика последнего дампа (для сообщений)
        private int _lastBackupRows = 0;

        public special_opportunities()
        {
            InitializeComponent();
            // Автобэкап при запуске программы
            AutoBackupIfNeeded();
        }

        private void special_opportunities_Load(object sender, EventArgs e)
        {
            comboBox1.Items.Clear();
            comboBox2.Items.Clear();
            comboBox1.Items.AddRange(tables.Keys.ToArray());
            comboBox2.Items.AddRange(tables.Keys.ToArray());
            comboBox1.SelectedIndex = 0;
            comboBox2.SelectedIndex = 0;

            // Если база только что создана — блокируем импорт/экспорт/бэкап
            if (Session.IsNewDatabase)
            {
                button1.Enabled = false; // Импорт
                button2.Enabled = false; // Экспорт
                button3.Enabled = false; // Резервное копирование
            }
        }

        // АВТОБЭКАП
        private void AutoBackupIfNeeded()
        {
            try
            {
                // Папка для автобэкапов рядом с .exe
                string folder = Path.Combine(Application.StartupPath, "AutoBackups");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                string todayFile = Path.Combine(folder, $"auto_backup_{DateTime.Now:yyyyMMdd}.sql");
                if (File.Exists(todayFile)) return; // Уже есть за сегодня

                // Строим SQL-дамп тем же кодом, что и в button3_Click
                string sql = BuildBackupSql();

                // Пишем во временный файл, потом переименовываем —
                // чтобы не оставить битый бэкап при сбое
                string tmpFile = todayFile + ".tmp";
                File.WriteAllText(tmpFile, sql, new UTF8Encoding(true));

                if (File.Exists(todayFile)) File.Delete(todayFile);
                File.Move(tmpFile, todayFile);

                // Чистим старые автобэкапы (старше 30 дней)
                CleanOldBackups(folder, 30);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка автобэкапа: " + ex.Message,
                    "Автобэкап", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Общая логика построения SQL-дампа.
        // Используется и в button3_Click, и в AutoBackupIfNeeded().
        private string BuildBackupSql()
        {
            var sb = new StringBuilder();
            sb.AppendLine("-- Резервная копия БД db23");
            sb.AppendLine("-- Дата: " + DateTime.Now);
            sb.AppendLine("SET NAMES utf8mb4;");
            sb.AppendLine("SET FOREIGN_KEY_CHECKS = 0;");
            sb.AppendLine("USE db23;");
            sb.AppendLine();

            int totalRows = 0;

            foreach (var tableName in tables.Values) // реальные имена таблиц
            {
                var dt = Db.Query("SELECT * FROM `" + tableName + "`");
                sb.AppendLine($"-- ---------- Таблица: {tableName} ({dt.Rows.Count} строк) ----------");

                foreach (DataRow row in dt.Rows)
                {
                    var cols = new StringBuilder();
                    var vals = new StringBuilder();

                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        cols.Append("`" + dt.Columns[i].ColumnName + "`");
                        object v = row[i];

                        if (v == DBNull.Value)
                            vals.Append("NULL");
                        else if (v is string || v is DateTime)
                            vals.Append("'" + v.ToString().Replace("\\", "\\\\").Replace("'", "''") + "'");
                        else
                            vals.Append(v.ToString());

                        if (i < dt.Columns.Count - 1)
                        {
                            cols.Append(",");
                            vals.Append(",");
                        }
                    }
                    sb.AppendLine($"INSERT INTO `{tableName}` ({cols}) VALUES ({vals});");
                    totalRows++;
                }
                sb.AppendLine();
            }

            sb.AppendLine("SET FOREIGN_KEY_CHECKS = 1;");
            sb.AppendLine($"-- Итого строк: {totalRows}");

            _lastBackupRows = totalRows;
            return sb.ToString();
        }

        // Удаление старых автобэкапов
        private void CleanOldBackups(string folder, int keepDays)
        {
            try
            {
                var cutoff = DateTime.Now.AddDays(-keepDays);
                foreach (var file in Directory.GetFiles(folder, "auto_backup_*.sql"))
                {
                    if (File.GetLastWriteTime(file) < cutoff)
                    {
                        try { File.Delete(file); }
                        catch { /* пропускаем занятые файлы */ }
                    }
                }
            }
            catch
            {
                // не критично — просто не чистим
            }
        }

        // =====================================================================
        // ИМПОРТ
        // =====================================================================
        private void button1_Click(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem == null)
            {
                MessageBox.Show("Выберите таблицу для импорта!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string displayName = comboBox1.SelectedItem.ToString();
            string realTableName = tables[displayName];

            using (var ofd = new OpenFileDialog
            {
                Filter = "CSV-файлы (*.csv)|*.csv|Все файлы (*.*)|*.*",
                Title = "Выберите CSV-файл для импорта"
            })
            {
                if (ofd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    // Читаем файл с учётом BOM
                    var lines = File.ReadAllLines(ofd.FileName, Encoding.UTF8);
                    //var lines = File.ReadAllLines(ofd.FileName, Encoding.Default);

                    if (lines.Length < 2)
                    {
                        MessageBox.Show("Файл пуст или содержит только заголовок.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // --- АВТООПРЕДЕЛЕНИЕ РАЗДЕЛИТЕЛЯ ---
                    char delimiter = DetectDelimiter(lines[0]);

                    // Парсим заголовки с учётом разделителя
                    var headers = ParseCsvLine(lines[0], delimiter);
                    for (int i = 0; i < headers.Count; i++)
                    {
                        // Убираем BOM и пробелы
                        headers[i] = headers[i].Trim().TrimStart('\uFEFF');
                    }

                    // Проверяем, существует ли база и таблица
                    try
                    {
                        var check = Db.Query("SELECT 1 FROM `" + realTableName + "` LIMIT 1");
                    }
                    catch (MySqlException ex) when (ex.Number == 1146) // Table doesn't exist
                    {
                        MessageBox.Show($"Таблица «{displayName}» не существует в базе данных!\nСначала создайте структуру БД.",
                            "Ошибка структуры", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    catch (MySqlException ex) when (ex.Number == 1049) // Unknown database
                    {
                        MessageBox.Show("База данных db23 не найдена!\nСоздайте её или восстановите структуру.",
                            "Ошибка базы данных", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    // Получаем реальную структуру таблицы из БД
                    var schema = Db.Query("SELECT * FROM `" + realTableName + "` LIMIT 0");
                    var dbColumns = new List<string>();
                    foreach (DataColumn col in schema.Columns)
                    {
                        dbColumns.Add(col.ColumnName.ToLower());
                    }

                    // Проверяем, что все колонки из CSV есть в БД
                    foreach (var h in headers)
                    {
                        if (!dbColumns.Contains(h.ToLower()))
                        {
                            MessageBox.Show($"В таблице «{displayName}» нет колонки «{h}».\n" +
                                            $"Доступные колонки в БД: {string.Join(", ", dbColumns)}",
                                "Ошибка структуры", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                    }

                    int inserted = 0;
                    int skipped = 0;
                    string lastError = "";

                    for (int i = 1; i < lines.Length; i++)
                    {
                        if (string.IsNullOrWhiteSpace(lines[i])) continue;

                        // Парсим строку с тем же разделителем
                        var vals = ParseCsvLine(lines[i], delimiter);

                        if (vals.Count != headers.Count)
                        {
                            skipped++;
                            lastError = $"Строка {i + 1}: количество значений ({vals.Count}) не совпадает с колонками ({headers.Count})";
                            continue;
                        }

                        var cols = string.Join(",", headers.Select(h => $"`{h}`"));
                        var prms = new MySqlParameter[headers.Count];
                        var placeholders = new string[headers.Count];

                        for (int j = 0; j < headers.Count; j++)
                        {
                            placeholders[j] = "@p" + j;
                            string raw = vals[j].Trim();
                            object value = string.IsNullOrEmpty(raw) ? (object)DBNull.Value : raw;
                            prms[j] = new MySqlParameter("@p" + j, value);
                        }

                        string sql = $"INSERT INTO `{realTableName}` ({cols}) VALUES ({string.Join(",", placeholders)})";

                        try
                        {
                            Db.Execute(sql, prms);
                            inserted++;
                        }
                        catch (MySqlException ex)
                        {
                            skipped++;
                            if (ex.Number != 1062) // Игнорируем дубликаты
                            {
                                lastError = $"Строка {i + 1}: {ex.Message}";
                            }
                        }
                    }

                    string msg = $"Импорт в «{displayName}» завершён.\nДобавлено: {inserted}\nПропущено: {skipped}";
                    if (!string.IsNullOrEmpty(lastError))
                    {
                        msg += $"\n\nПоследняя ошибка:\n{lastError}";
                    }

                    MessageBox.Show(msg, "Импорт", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Критическая ошибка импорта: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // =====================================================================
        // ЭКСПОРТ
        // =====================================================================
        private void button2_Click(object sender, EventArgs e)
        {
            if (comboBox2.SelectedItem == null)
            {
                MessageBox.Show("Выберите таблицу для экспорта!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string displayName = comboBox2.SelectedItem.ToString();
            string realTableName = tables[displayName];

            using (var sfd = new SaveFileDialog
            {
                Filter = "CSV-файлы (*.csv)|*.csv",
                FileName = "db23_" + realTableName + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv",
                Title = "Куда сохранить CSV-файл"
            })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    var dt = Db.Query("SELECT * FROM `" + realTableName + "`");

                    var sb = new StringBuilder();

                    // Заголовки
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        sb.Append(dt.Columns[i].ColumnName);
                        if (i < dt.Columns.Count - 1) sb.Append(',');
                    }
                    sb.AppendLine();

                    // Данные
                    foreach (DataRow row in dt.Rows)
                    {
                        for (int i = 0; i < dt.Columns.Count; i++)
                        {
                            object v = row[i];
                            string s;

                            if (v == DBNull.Value)
                                s = "";
                            else
                                s = v.ToString();

                            // Если в строке есть запятая, кавычки или перенос строки — оборачиваем в кавычки
                            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r"))
                            {
                                s = "\"" + s.Replace("\"", "\"\"") + "\"";
                            }

                            sb.Append(s);
                            if (i < dt.Columns.Count - 1) sb.Append(',');
                        }
                        sb.AppendLine();
                    }

                    // Пишем в UTF-8 с BOM
                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));

                    MessageBox.Show($"Таблица «{displayName}» экспортирована.\nЗаписей: {dt.Rows.Count}",
                        "Экспорт", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка экспорта: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // =====================================================================
        // РЕЗЕРВНОЕ КОПИРОВАНИЕ И ВОССТАНОВЛЕНИЕ
        // =====================================================================
        private void button3_Click(object sender, EventArgs e)
        {
            using (var sfd = new SaveFileDialog
            {
                Filter = "SQL-файлы (*.sql)|*.sql",
                FileName = "backup_db23_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".sql",
                Title = "Куда сохранить резервную копию"
            })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    string sql = BuildBackupSql();
                    File.WriteAllText(sfd.FileName, sql, new UTF8Encoding(true));

                    MessageBox.Show($"Резервная копия создана.\nТаблиц: {tables.Count}\nСтрок: {_lastBackupRows}",
                        "Резервное копирование", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка резервного копирования: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Восстановление перезапишет существующие данные.\nПродолжить?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            using (var ofd = new OpenFileDialog
            {
                Filter = "SQL-файлы (*.sql)|*.sql",
                Title = "Выберите SQL-файл для восстановления"
            })
            {
                if (ofd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    // Читаем весь текст файла
                    string sqlText = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                    //string connectionString = "server=127.0.0.1;port=3306;user=root;password=root;database=db23;charset=utf8;";
                    // Строка подключения — из App.config (те же ключи, что в SettingsForm)
                    string connectionString =
                        $"server={ConfigurationManager.AppSettings["host"]};" +
                        $"port=3306;" +
                        $"user={ConfigurationManager.AppSettings["uid"]};" +
                        $"password={ConfigurationManager.AppSettings["pwd"]};" +
                        $"database={ConfigurationManager.AppSettings["database"]};" +
                        $"charset=utf8;";
                    using (var conn = new MySqlConnection(connectionString))
                    {
                        conn.Open();
                        // MySqlScript сам разберет команды, комментарии и кавычки
                        MySqlScript script = new MySqlScript(conn, sqlText);
                        script.Execute();
                    }

                    MessageBox.Show("Восстановление БД успешно завершено!", "Успех",
      MessageBoxButtons.OK, MessageBoxIcon.Information);

                    Session.IsNewDatabase = false; // Снимаем ограничения
                    button1.Enabled = true;
                    button2.Enabled = true;
                    button3.Enabled = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка восстановления: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {
            this.Hide();
            new administrator_menu().ShowDialog();
            this.Show();
        }

        // =====================================================================
        // МЕТОД ДЛЯ ПАРСИНГА CSV
        // =====================================================================
        /// <summary>
        /// Разбирает строку CSV с учётом кавычек и указанного разделителя.
        /// </summary>
        /// <param name="line">Строка для разбора.</param>
        /// <param name="delimiter">Разделитель (запятая или точка с запятой).</param>
        private List<string> ParseCsvLine(string line, char delimiter)
        {
            var result = new List<string>();
            bool inQuotes = false;
            var current = new StringBuilder();

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    // Если это экранированная кавычка ("") — добавляем одну кавычку
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    // Иначе переключаем режим "внутри кавычек"
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                // Если это разделитель и мы не внутри кавычек — это конец значения
                else if (c == delimiter && !inQuotes)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                // Иначе добавляем символ к текущему значению
                else
                {
                    current.Append(c);
                }
            }
            result.Add(current.ToString());
            return result;
        }

        /// <summary>
        /// Автоматически определяет разделитель в CSV-файле (запятая или точка с запятой).
        /// Берёт первую строку (заголовки) и смотрит, каких символов больше.
        /// </summary>
        private char DetectDelimiter(string firstLine)
        {
            // Считаем количество запятых и точек с запятой в первой строке
            int commas = firstLine.Count(c => c == ',');
            int semicolons = firstLine.Count(c => c == ';');

            // Если точек с запятой больше — используем их, иначе запятую
            return semicolons > commas ? ';' : ',';
        }
    }
}