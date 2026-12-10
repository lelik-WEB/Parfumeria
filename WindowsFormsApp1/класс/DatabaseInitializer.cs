using MySql.Data.MySqlClient;
using System;
using System.Configuration;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public static class DatabaseInitializer
    {
        private static string MasterConnectionString =>
    $"server={ConfigurationManager.AppSettings["host"]};" +
    $"port=3306;" +
    $"user={ConfigurationManager.AppSettings["uid"]};" +
    $"password={ConfigurationManager.AppSettings["pwd"]};";
        //// Строка подключения БЕЗ указания базы данных (чтобы можно было её создать)
        //private const string MasterConnectionString =
        //    "server=127.0.0.1;port=3306;user=root;password=root;";

        public static bool EnsureDatabaseExists()
        {
            try
            {
                // 1. Подключаемся к серверу MySQL (без выбора БД)
                using (var conn = new MySqlConnection(MasterConnectionString))
                {
                    conn.Open();

                    // 2. Создаем базу данных, если её нет
                    using (var cmd = new MySqlCommand("CREATE DATABASE IF NOT EXISTS db23 CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;", conn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    // 3. Переключаемся на эту базу
                    conn.ChangeDatabase("db23");

                    // 4. Создаем таблицы, если их нет
                    CreateTables(conn);

                    // 5. Проверяем, есть ли пользователи. Если нет — добавляем админа.
                    EnsureAdminUser(conn);
                }
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при инициализации базы данных:\n" + ex.Message,
                    "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private static void CreateTables(MySqlConnection conn)
        {
            string[] queries = new string[]
            {
                "USE db23",
                // Таблица Роли
                @"CREATE TABLE IF NOT EXISTS Roles (
                    id_Role INT PRIMARY KEY AUTO_INCREMENT,
                    roles VARCHAR(50) NOT NULL UNIQUE
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;",

                // Таблица Пользователи
                @"CREATE TABLE IF NOT EXISTS Users (
                    id_User INT PRIMARY KEY AUTO_INCREMENT,
                    Login VARCHAR(25) NOT NULL UNIQUE,
                    Password VARCHAR(64) NOT NULL,
                    Full_Name VARCHAR(80) NOT NULL,
                    Role_id INT NOT NULL,
                    FOREIGN KEY (Role_id) REFERENCES Roles(id_Role)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;",

                // Таблица Категории
                @"CREATE TABLE IF NOT EXISTS Categories (
                    id_Category INT PRIMARY KEY AUTO_INCREMENT,
                    name VARCHAR(50) NOT NULL UNIQUE
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;",

                // Таблица Статусы
                @"CREATE TABLE IF NOT EXISTS Order_Status (
                    id_status INT PRIMARY KEY AUTO_INCREMENT,
                    status VARCHAR(20) NOT NULL UNIQUE
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;",

                // Таблица Товары
                @"CREATE TABLE IF NOT EXISTS Products (
                    article INT PRIMARY KEY,
                    name_product VARCHAR(50) NOT NULL,
                    descriptions TEXT,
                    count INT NOT NULL DEFAULT 0,
                    price DECIMAL(10,2) NOT NULL,
                    photo VARCHAR(50) NULL,
                    Category_id INT NOT NULL,
                    FOREIGN KEY (Category_id) REFERENCES Categories(id_Category),
                    CHECK (count >= 0),
                    CHECK (price > 0)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;",

                // Таблица Клиенты
                @"CREATE TABLE IF NOT EXISTS Clients (
                    id_clients INT PRIMARY KEY AUTO_INCREMENT,
                    FIO_clients VARCHAR(500) NOT NULL,
                    mobila_clients BIGINT NOT NULL UNIQUE
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;",

                // Таблица Заказы
                @"CREATE TABLE IF NOT EXISTS Orders (
                    id_Order INT PRIMARY KEY AUTO_INCREMENT,
                    date DATE NOT NULL,
                    FIO_clients INT NOT NULL,
                    User_id INT NOT NULL,
                    Status_id INT NOT NULL,
                    Category_id INT NOT NULL,
                    FOREIGN KEY (FIO_clients) REFERENCES Clients(id_clients) ON DELETE RESTRICT ON UPDATE CASCADE,
                    FOREIGN KEY (User_id) REFERENCES Users(id_User) ON DELETE RESTRICT ON UPDATE CASCADE,
                    FOREIGN KEY (Status_id) REFERENCES Order_Status(id_status) ON DELETE RESTRICT ON UPDATE CASCADE,
                    FOREIGN KEY (Category_id) REFERENCES Categories(id_Category) ON DELETE RESTRICT ON UPDATE CASCADE
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;",

                // Таблица Состав заказа
                @"CREATE TABLE IF NOT EXISTS Order_Contents (
                    id_order_contents INT PRIMARY KEY AUTO_INCREMENT,
                    Order_id INT NOT NULL,
                    Product_article INT NOT NULL,
                    count INT NOT NULL DEFAULT 1,
                    price_per_unit DECIMAL(10,2) NOT NULL,
                    FOREIGN KEY (Order_id) REFERENCES Orders(id_Order) ON DELETE CASCADE,
                    FOREIGN KEY (Product_article) REFERENCES Products(article) ON DELETE RESTRICT,
                    CHECK (count > 0),
                    CHECK (price_per_unit > 0)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;",
                
                //Таблица списания товаров
                                @"CREATE TABLE IF NOT EXISTS WriteOffs (
                    id_writeoff INT PRIMARY KEY AUTO_INCREMENT,
                    product_article INT NOT NULL,
                    quantity INT NOT NULL,
                    reason VARCHAR(200) NULL,
                    writeoff_date DATE NOT NULL,
                    FOREIGN KEY (product_article) REFERENCES Products(article) ON DELETE RESTRICT,
                    CHECK (quantity > 0)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;"

            };

            foreach (var query in queries)
            {
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }

            // Заполняем справочники начальными данными (если они пусты)
            ExecuteIfEmpty(conn, "Roles", "INSERT INTO Roles (roles) VALUES ('Администратор'), ('Товаровед'), ('Продавец');");
            ExecuteIfEmpty(conn, "Order_Status", "INSERT INTO Order_Status (status) VALUES ('Отменен'), ('Завершён');");
            ExecuteIfEmpty(conn, "Categories", "INSERT INTO Categories (name) VALUES ('Женская парфюмерия'), ('Мужская парфюмерия');");
        }

        private static void ExecuteIfEmpty(MySqlConnection conn, string tableName, string insertQuery)
        {
            using (var checkCmd = new MySqlCommand($"SELECT COUNT(*) FROM {tableName}", conn))
            {
                long count = (long)checkCmd.ExecuteScalar();
                if (count == 0)
                {
                    using (var insertCmd = new MySqlCommand(insertQuery, conn))
                    {
                        insertCmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private static void EnsureAdminUser(MySqlConnection conn)
        {
            // Проверяем, есть ли хотя бы один пользователь
            using (var checkCmd = new MySqlCommand("SELECT COUNT(*) FROM Users", conn))
            {
                long count = (long)checkCmd.ExecuteScalar();
                if (count == 0)
                {
                    // Добавляем администратора по умолчанию (Логин: admin01, Пароль: 12345)
                    string insertAdmin = @"
                        INSERT INTO Users (Login, Password, Full_Name, Role_id) 
                        VALUES ('admin01', '12345', 'Иванов Иван Иванович', 1);";
                    using (var insertCmd = new MySqlCommand(insertAdmin, conn))
                    {
                        insertCmd.ExecuteNonQuery();
                    }
                }
            }
        }
    }
}