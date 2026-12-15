DROP DATABASE IF EXISTS db23;
CREATE DATABASE db23
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_0900_ai_ci;
USE db23;

CREATE TABLE Categories (
    id_Category INT PRIMARY KEY AUTO_INCREMENT,
    name        VARCHAR(50) NOT NULL UNIQUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO Categories (name) VALUES
('Женская парфюмерия'),
('Мужская парфюмерия');

-- 2 СТАТУСА (1 - Отменен, 2 - Завершён)
CREATE TABLE Order_Status (
    id_status INT PRIMARY KEY AUTO_INCREMENT,
    status    VARCHAR(20) NOT NULL UNIQUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO Order_Status (status) VALUES
('Отменен'), ('Завершён');

CREATE TABLE Roles (
    id_Role INT PRIMARY KEY AUTO_INCREMENT,
    roles   VARCHAR(50) NOT NULL UNIQUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO Roles (roles) VALUES
('Администратор'), ('Товаровед'), ('Продавец');

CREATE TABLE Users (
    id_User   INT PRIMARY KEY AUTO_INCREMENT,
    Login     VARCHAR(25) NOT NULL UNIQUE,
    Password  VARCHAR(64) NOT NULL,
    Full_Name VARCHAR(80) NOT NULL,
    Role_id   INT NOT NULL,
    FOREIGN KEY (Role_id) REFERENCES Roles(id_Role)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

SET @pwd_hash = SHA2('12345', 256);

INSERT INTO Users (Login, Password, Full_Name, Role_id) VALUES
('admin01',  @pwd_hash, 'Иванов Иван Иванович',         1),
('admin02',  @pwd_hash, 'Петров Петр Петрович',         1),
('tovar01',  @pwd_hash, 'Сидорова Анна Сергеевна',      2),
('tovar02',  @pwd_hash, 'Кузнецова Мария Ивановна',     2),
('tovar03',  @pwd_hash, 'Смирнов Алексей Викторович',   2),
('tovar04',  @pwd_hash, 'Волкова Ольга Дмитриевна',     2),
('tovar05',  @pwd_hash, 'Морозов Денис Андреевич',      2),
('tovar06',  @pwd_hash, 'Павлова Екатерина Игоревна',   2),
('tovar07',  @pwd_hash, 'Соколов Артем Олегович',       2),
('tovar08',  @pwd_hash, 'Николаева Дарья Павловна',     2),
('kassir01', @pwd_hash, 'Федорова Наталья Сергеевна',   3),
('kassir02', @pwd_hash, 'Егоров Михаил Александрович',  3),
('kassir03', @pwd_hash, 'Андреева Ирина Викторовна',    3),
('kassir04', @pwd_hash, 'Алексеев Сергей Петрович',     3),
('kassir05', @pwd_hash, 'Лебедева Татьяна Юрьевна',     3),
('kassir06', @pwd_hash, 'Семенов Илья Дмитриевич',      3),
('kassir07', @pwd_hash, 'Козлова Светлана Игоревна',    3),
('kassir08', @pwd_hash, 'Виноградов Павел Андреевич',   3),
('kassir09', @pwd_hash, 'Белова Юлия Александровна',    3),
('kassir10', @pwd_hash, 'Орлов Никита Сергеевич',       3),
('user021',  @pwd_hash, 'Григорьева Алина Олеговна',    3),
('user022',  @pwd_hash, 'Тимофеев Роман Викторович',    3),
('user023',  @pwd_hash, 'Ковалева Полина Дмитриевна',   3),
('user024',  @pwd_hash, 'Максимов Егор Павлович',       3),
('user025',  @pwd_hash, 'Фролова Вероника Игоревна',    3),
('user026',  @pwd_hash, 'Гусев Кирилл Андреевич',       3),
('user027',  @pwd_hash, 'Романова Елизавета Сергеевна', 3),
('user028',  @pwd_hash, 'Зайцев Владислав Олегович',    3),
('user029',  @pwd_hash, 'Крылова Арина Павловна',       3),
('user030',  @pwd_hash, 'Медведев Матвей Дмитриевич',   3),
('user031',  @pwd_hash, 'Ершова Ксения Викторовна',     3),
('user032',  @pwd_hash, 'Филиппов Даниил Сергеевич',    3),
('user033',  @pwd_hash, 'Лазарева Милана Игоревна',     3),
('user034',  @pwd_hash, 'Тарасов Лев Андреевич',        3),
('user035',  @pwd_hash, 'Пономарева Ева Олеговна',      3),
('user036',  @pwd_hash, 'Данилов Марк Павлович',        3),
('user037',  @pwd_hash, 'Сергеева София Дмитриевна',    3),
('user038',  @pwd_hash, 'Кузьмин Арсений Викторович',   3),
('user039',  @pwd_hash, 'Потапова Варвара Сергеевна',   3),
('user040',  @pwd_hash, 'Богданов Тимофей Игоревич',    3),
('user041',  @pwd_hash, 'Кириллова Алиса Андреевна',    3),
('user042',  @pwd_hash, 'Матвеев Гордей Олегович',      3),
('user043',  @pwd_hash, 'Никитина Кира Павловна',       3),
('user044',  @pwd_hash, 'Дмитриев Савелий Дмитриевич',  3),
('user045',  @pwd_hash, 'Осипова Таисия Викторовна',    3),
('user046',  @pwd_hash, 'Новиков Ярослав Сергеевич',    3),
('user047',  @pwd_hash, 'Лапина Валерия Игоревна',      3),
('user048',  @pwd_hash, 'Поляков Мирон Андреевич',      3),
('user049',  @pwd_hash, 'Чернова Амелия Олеговна',      3),
('user050',  @pwd_hash, 'Щербаков Тихон Павлович',      3);

CREATE TABLE Products (
    article      INT PRIMARY KEY,
    name_product VARCHAR(50) NOT NULL,
    descriptions TEXT,
    count        INT NOT NULL DEFAULT 0,
    price        DECIMAL(10,2) NOT NULL,
    photo        VARCHAR(50) NULL,
    Category_id  INT NOT NULL,
    FOREIGN KEY (Category_id) REFERENCES Categories(id_Category),
    CHECK (count >= 0),
    CHECK (price > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO Products (article, name_product, descriptions, count, price, photo, Category_id) VALUES
(1001, 'Chanel No5',    'Классический женский аромат',   25, 12500.00, 'p1001.png', 1),
(1002, 'Dior Sauvage',  'Мужской свежий аромат',          30, 11200.00, 'p1002.png', 2),
(1003, 'J adore Dior',  'Женский цветочный аромат',       18, 13400.00, 'p1003.png', 1),
(1004, 'Bleu de Chanel','Мужской древесно-фужерный',      22, 10800.00, 'p1004.png', 2),
(1005, 'Miss Dior',     'Женский цветочно-шипровый',      15, 11900.00, 'p1005.png', 1),
(1006, 'Acqua di Gio',  'Мужской свежий морской',         27,  9800.00, 'p1006.png', 2),
(1007, 'La Vie Est Belle','Женский сладкий аромат',       20, 12300.00, 'p1007.png', 1),
(1008, 'Invictus',      'Мужской спортивный аромат',      14,  9500.00, 'p1008.png', 2),
(1009, 'Coco Mademoiselle','Женский шипровый аромат',     12, 13100.00, 'p1009.png', 1),
(1010, 'Y Eau de Parfum','Мужской аромат',                19, 10500.00, 'p1010.png', 2);

CREATE TABLE Clients (
    id_clients     INT PRIMARY KEY AUTO_INCREMENT,
    FIO_clients    VARCHAR(500) NOT NULL,
    mobila_clients BIGINT NOT NULL UNIQUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO Clients (FIO_clients, mobila_clients) VALUES
('Иванов Иван Иванович',        79161234501),
('Петрова Анна Сергеевна',      79161234502),
('Сидоров Петр Алексеевич',     79161234503),
('Кузнецова Мария Ивановна',    79161234504),
('Смирнов Алексей Дмитриевич',  79161234505),
('Волкова Елена Андреевна',     79161234506),
('Морозов Дмитрий Сергеевич',   79161234507),
('Новикова Ольга Павловна',     79161234508),
('Федоров Николай Викторович',  79161234509),
('Егорова Татьяна Владимировна',79161234510);

CREATE TABLE Orders (
    id_Order       INT PRIMARY KEY AUTO_INCREMENT,
    date           DATE NOT NULL,
    FIO_clients    INT NOT NULL,
    User_id        INT NOT NULL,
    Status_id      INT NOT NULL,
    Category_id    INT NOT NULL,
    FOREIGN KEY (FIO_clients) REFERENCES Clients(id_clients)   ON DELETE RESTRICT ON UPDATE CASCADE,
    FOREIGN KEY (User_id)     REFERENCES Users(id_User)        ON DELETE RESTRICT ON UPDATE CASCADE,
    FOREIGN KEY (Status_id)   REFERENCES Order_Status(id_status) ON DELETE RESTRICT ON UPDATE CASCADE,
    FOREIGN KEY (Category_id) REFERENCES Categories(id_Category) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 50 заказов (id 1..50)
INSERT INTO Orders (date, FIO_clients, User_id, Status_id, Category_id) VALUES
('2026-09-15', 1, 11, 1, 1),
('2026-09-15', 2, 12, 2, 1),
('2026-09-16', 3, 13, 1, 2),
('2026-09-16', 4, 14, 2, 2),
('2026-09-17', 5, 15, 1, 1),
('2026-09-17', 6, 16, 2, 1),
('2026-09-18', 7, 17, 1, 2),
('2026-09-18', 8, 18, 2, 2),
('2026-09-19', 9, 19, 1, 1),
('2026-09-19', 10, 20, 2, 1),
('2026-09-20', 1, 21, 1, 2),
('2026-09-20', 2, 22, 2, 2),
('2026-09-21', 3, 23, 1, 1),
('2026-09-21', 4, 24, 2, 1),
('2026-09-22', 5, 25, 1, 2),
('2026-09-22', 6, 26, 2, 2),
('2026-09-23', 7, 27, 1, 1),
('2026-09-23', 8, 28, 2, 1),
('2026-09-24', 9, 29, 1, 2),
('2026-09-24', 10, 30, 2, 2),
('2026-09-25', 1, 31, 1, 1),
('2026-09-25', 2, 32, 2, 1),
('2026-09-26', 3, 33, 1, 2),
('2026-09-26', 4, 34, 2, 2),
('2026-09-27', 5, 35, 1, 1),
('2026-09-27', 6, 36, 2, 1),
('2026-09-28', 7, 37, 1, 2),
('2026-09-28', 8, 38, 2, 2),
('2026-09-29', 9, 39, 1, 1),
('2026-09-29', 10, 40, 2, 1),
('2026-09-30', 1, 41, 1, 2),
('2026-09-30', 2, 42, 2, 2),
('2026-09-15', 3, 43, 1, 1),
('2026-09-16', 4, 44, 2, 1),
('2026-09-17', 5, 45, 1, 2),
('2026-09-18', 6, 46, 2, 2),
('2026-09-19', 7, 47, 1, 1),
('2026-09-20', 8, 48, 2, 1),
('2026-09-21', 9, 49, 1, 2),
('2026-09-22', 10, 50, 2, 2),
('2026-09-23', 1, 11, 1, 1),
('2026-09-24', 2, 12, 2, 1),
('2026-09-25', 3, 13, 1, 2),
('2026-09-26', 4, 14, 2, 2),
('2026-09-27', 5, 15, 1, 1),
('2026-09-28', 6, 16, 2, 1),
('2026-09-29', 7, 17, 1, 2),
('2026-09-30', 8, 18, 2, 2),
('2026-09-15', 9, 19, 1, 1),
('2026-09-16', 10, 20, 2, 1);

CREATE TABLE Order_Contents (
    id_order_contents INT PRIMARY KEY AUTO_INCREMENT,
    Order_id          INT NOT NULL,
    Product_article   INT NOT NULL,
    count             INT NOT NULL DEFAULT 1,
    price_per_unit    DECIMAL(10,2) NOT NULL,
    FOREIGN KEY (Order_id) REFERENCES Orders(id_Order)      ON DELETE CASCADE,
    FOREIGN KEY (Product_article) REFERENCES Products(article)     ON DELETE RESTRICT,
    CHECK (count > 0),
    CHECK (price_per_unit > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE WriteOffs (
    id_WriteOff   INT PRIMARY KEY AUTO_INCREMENT,
    id_Product    INT NOT NULL,
    Quantity      INT NOT NULL,
    Reason        VARCHAR(100) NOT NULL,
    TotalSum      DECIMAL(10,2) NOT NULL,
    Date_WriteOff DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    User_id       INT NOT NULL,
    FOREIGN KEY (id_Product) REFERENCES Products(article)  ON DELETE RESTRICT ON UPDATE CASCADE,
    FOREIGN KEY (User_id)    REFERENCES Users(id_User)     ON DELETE RESTRICT ON UPDATE CASCADE,
    CHECK (Quantity > 0),
    CHECK (TotalSum >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO Order_Contents (Order_id, Product_article, count, price_per_unit) VALUES
(1, 1001, 1, 12500.00),
(1, 1005, 2,  8900.00),
(2, 1002, 1,  9800.00),
(3, 1003, 1, 11200.00),
(4, 1004, 2, 10500.00),
(5, 1006, 1,  7600.00),
(5, 1010, 1,  7900.00),
(6, 1007, 1,  9400.00),
(7, 1008, 1,  8200.00),
(8, 1009, 1, 11800.00);

SELECT 'Categories'      AS TableName, COUNT(*) AS RowsCount FROM Categories
UNION ALL SELECT 'Order_Status',     COUNT(*) FROM Order_Status
UNION ALL SELECT 'Roles',            COUNT(*) FROM Roles
UNION ALL SELECT 'Users',            COUNT(*) FROM Users
UNION ALL SELECT 'Products',         COUNT(*) FROM Products
UNION ALL SELECT 'Clients',          COUNT(*) FROM Clients
UNION ALL SELECT 'Orders',           COUNT(*) FROM Orders
UNION ALL SELECT 'Order_Contents',   COUNT(*) FROM Order_Contents;

-- ============================================================
-- БЛОК ИЗМЕНЕНИЯ РАСШИРЕНИЙ И ПРОВЕРКА
-- ============================================================
USE db23;


UPDATE Products SET photo = 'p1001.png' WHERE article = 1001;
UPDATE Products SET photo = 'p1002.png' WHERE article = 1002;
UPDATE Products SET photo = 'p1003.png' WHERE article = 1003;
UPDATE Products SET photo = 'p1004.png' WHERE article = 1004;
UPDATE Products SET photo = 'p1005.png' WHERE article = 1005;
UPDATE Products SET photo = 'p1006.png' WHERE article = 1006;
UPDATE Products SET photo = 'p1007.png' WHERE article = 1007;
UPDATE Products SET photo = 'p1008.png' WHERE article = 1008;
UPDATE Products SET photo = 'p1009.png' WHERE article = 1009;
UPDATE Products SET photo = 'p1010.png' WHERE article = 1010;
UPDATE Products SET photo = 'p1011.png' WHERE article = 1011;
UPDATE Products SET photo = 'p1012.png' WHERE article = 1012;

-- Проверка, что пароли стали хешами
SELECT id_User, Login, Password FROM Users LIMIT 5;
SELECT * FROM db23.products;