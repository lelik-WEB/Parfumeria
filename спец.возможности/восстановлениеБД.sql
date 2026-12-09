DROP DATABASE IF EXISTS db23;
CREATE DATABASE db23
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_0900_ai_ci;
USE db23;

CREATE TABLE Categories (
    id_Category INT PRIMARY KEY AUTO_INCREMENT,
    name        VARCHAR(50) NOT NULL UNIQUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


-- 2 СТАТУСА (1 - Отменен, 2 - Завершён)
CREATE TABLE Order_Status (
    id_status INT PRIMARY KEY AUTO_INCREMENT,
    status    VARCHAR(20) NOT NULL UNIQUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


CREATE TABLE Roles (
    id_Role INT PRIMARY KEY AUTO_INCREMENT,
    roles   VARCHAR(50) NOT NULL UNIQUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


CREATE TABLE Users (
    id_User   INT PRIMARY KEY AUTO_INCREMENT,
    Login     VARCHAR(25) NOT NULL UNIQUE,
    Password  VARCHAR(64) NOT NULL,
    Full_Name VARCHAR(80) NOT NULL,
    Role_id   INT NOT NULL,
    FOREIGN KEY (Role_id) REFERENCES Roles(id_Role)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;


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

CREATE TABLE Clients (
    id_clients     INT PRIMARY KEY AUTO_INCREMENT,
    FIO_clients    VARCHAR(500) NOT NULL,
    mobila_clients BIGINT NOT NULL UNIQUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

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

SELECT * FROM db23.products;  