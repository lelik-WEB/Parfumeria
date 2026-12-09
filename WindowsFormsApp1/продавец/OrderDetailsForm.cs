using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace WindowsFormsApp1
{
    public partial class OrderDetailsForm : Form
    {
        private int orderId;
        private bool showRevenue;
        private const string PlaceholderFile = "p1013.png";

        // Конструктор 1: Для продавца (без выручки)
        public OrderDetailsForm(int id)
        {
            InitializeComponent();
            orderId = id;
            showRevenue = false;
        }

        // Конструктор 2: Для товароведа (с выручкой)
        public OrderDetailsForm(int id, bool showRevenue)
        {
            InitializeComponent();
            orderId = id;
            this.showRevenue = showRevenue;
        }

        private void OrderDetailsForm_Load(object sender, EventArgs e)
        {
            LoadDetails();
        }

        private void LoadDetails()
        {
            try
            {
                // 1. Получаем общую информацию о заказе
                string infoQuery = @"
                    SELECT o.id_Order, o.date, c.FIO_clients, s.status
                    FROM Orders o
                    JOIN Clients c ON o.FIO_clients = c.id_clients
                    JOIN Order_Status s ON o.Status_id = s.id_status
                    WHERE o.id_Order = @orderId";

                DataTable dtInfo = Db.Query(infoQuery, new MySqlParameter("@orderId", orderId));

                if (dtInfo.Rows.Count == 0)
                {
                    MessageBox.Show("Заказ не найден!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    this.Close();
                    return;
                }

                // Устанавливаем заголовок формы
                this.Text = $"Детали заказа №{orderId}";
                string status = dtInfo.Rows[0]["status"].ToString();
                labelTitle.Text = $"Состав заказа №{orderId} от {Convert.ToDateTime(dtInfo.Rows[0]["date"]):dd.MM.yyyy} (Статус: {status})";

                // 2. Получаем состав заказа
                string itemsQuery = @"
                    SELECT 
                        p.article,
                        p.name_product,
                        p.descriptions,
                        oc.count,
                        oc.price_per_unit,
                        p.photo
                    FROM Order_Contents oc
                    JOIN Products p ON oc.Product_article = p.article
                    WHERE oc.Order_id = @orderId";

                DataTable dtItems = Db.Query(itemsQuery, new MySqlParameter("@orderId", orderId));

                if (dtItems.Rows.Count == 0)
                {
                    MessageBox.Show($"В заказе №{orderId} нет товаров.", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                    return;
                }

                // Очищаем панель
                flowLayoutPanelDetails.Controls.Clear();

                decimal total = 0;

                // Создаём карточку для каждого товара
                foreach (DataRow row in dtItems.Rows)
                {
                    int article = Convert.ToInt32(row["article"]);
                    string name = row["name_product"].ToString();
                    string desc = row["descriptions"].ToString();
                    int count = Convert.ToInt32(row["count"]);
                    decimal price = Convert.ToDecimal(row["price_per_unit"]);
                    decimal sum = count * price;
                    string photoFile = row["photo"]?.ToString() ?? "";

                    total += sum;

                    CreateItemCard(article, name, desc, count, price, sum, photoFile);
                }

                labelTotal.Text = $"ИТОГО: {total:N2} руб.";

                // === ЕСЛИ НУЖНА ВЫРУЧКА (для товароведа) ===
                if (showRevenue)
                {
                    labelTitle.Text += $" | Выручка: {total:N2} руб.";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки деталей заказа: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }

        // Метод создания карточки товара в заказе
        private void CreateItemCard(int article, string name, string desc, int count, decimal price, decimal sum, string photoFile)
        {
            // Панель карточки
            Panel card = new Panel();
            card.Width = 600;
            card.Height = 120;
            card.BorderStyle = BorderStyle.FixedSingle;
            card.BackColor = Color.White;
            card.Margin = new Padding(5);

            // 1. Фото
            PictureBox pb = new PictureBox();
            pb.Location = new Point(10, 10);
            pb.Size = new Size(100, 100);
            pb.SizeMode = PictureBoxSizeMode.Zoom;
            pb.BorderStyle = BorderStyle.FixedSingle;
            pb.Image = LoadImage(photoFile);

            // 2. Информация
            Label lblName = new Label();
            lblName.Text = name;
            lblName.Font = new Font("Arial", 10, FontStyle.Bold);
            lblName.Location = new Point(120, 10);
            lblName.AutoSize = true;

            Label lblCount = new Label();
            lblCount.Text = $"Кол-во: {count} шт.";
            lblCount.Location = new Point(120, 35);
            lblCount.AutoSize = true;

            Label lblPrice = new Label();
            lblPrice.Text = $"Цена: {price:N2} руб.";
            lblPrice.Location = new Point(120, 55);
            lblPrice.AutoSize = true;

            Label lblSum = new Label();
            lblSum.Text = $"Сумма: {sum:N2} руб.";
            lblSum.Font = new Font("Arial", 10, FontStyle.Bold);
            lblSum.ForeColor = Color.Coral;
            lblSum.Location = new Point(120, 75);
            lblSum.AutoSize = true;

            card.Controls.Add(pb);
            card.Controls.Add(lblName);
            card.Controls.Add(lblCount);
            card.Controls.Add(lblPrice);
            card.Controls.Add(lblSum);

            flowLayoutPanelDetails.Controls.Add(card);
        }

        // Загрузка картинки или заглушки
        private Image LoadImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return LoadPlaceholder();

            string path = Path.Combine(Application.StartupPath, "Recuserse", fileName);
            if (!File.Exists(path))
            {
                string alt = Path.GetFullPath(Path.Combine(Application.StartupPath, "..", "Recuserse", fileName));
                if (File.Exists(alt)) path = alt;
            }

            if (File.Exists(path))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    using (var ms = new MemoryStream(bytes))
                    {
                        return Image.FromStream(ms);
                    }
                }
                catch { return LoadPlaceholder(); }
            }
            return LoadPlaceholder();
        }

        private Image LoadPlaceholder()
        {
            string placeholderPath = Path.Combine(Application.StartupPath, "Recuserse", PlaceholderFile);
            if (!File.Exists(placeholderPath))
            {
                string alt = Path.GetFullPath(Path.Combine(Application.StartupPath, "..", "Recuserse", PlaceholderFile));
                if (File.Exists(alt)) placeholderPath = alt;
            }

            if (File.Exists(placeholderPath))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(placeholderPath);
                    using (var ms = new MemoryStream(bytes))
                    {
                        return Image.FromStream(ms);
                    }
                }
                catch { }
            }
            return null;
        }

        private void buttonClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}