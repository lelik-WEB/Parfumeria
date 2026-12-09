using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace WindowsFormsApp1
{
    public partial class OrderDetailsForm : Form
    {
        private int orderId;
        private bool showRevenue; // Флаг: показывать ли сумму выручки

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
                        p.name_product AS 'Товар',
                        oc.count AS 'Кол-во',
                        oc.price_per_unit AS 'Цена',
                        (oc.count * oc.price_per_unit) AS 'Сумма'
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

                // Привязываем данные к таблице
                dataGridView1.DataSource = dtItems;

                // Настройка внешнего вида таблицы
                dataGridView1.Columns["Товар"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dataGridView1.Columns["Кол-во"].Width = 70;
                dataGridView1.Columns["Цена"].Width = 100;
                dataGridView1.Columns["Сумма"].Width = 100;
                dataGridView1.Columns["Кол-во"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                dataGridView1.Columns["Цена"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dataGridView1.Columns["Сумма"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dataGridView1.Columns["Цена"].DefaultCellStyle.Format = "N2";
                dataGridView1.Columns["Сумма"].DefaultCellStyle.Format = "N2";

                // Считаем итог
                decimal total = 0;
                foreach (DataRow row in dtItems.Rows)
                {
                    total += Convert.ToDecimal(row["Сумма"]);
                }

                labelTotal.Text = $"ИТОГО: {total:N2} руб.";

                // === ЕСЛИ НУЖНА ВЫРУЧКА (для товароведа) ===
                if (showRevenue)
                {
                    // Можно добавить отдельную метку или дописать в заголовок
                    // Здесь мы дописываем в заголовок, чтобы не менять дизайн формы
                    labelTitle.Text += $" | Выручка: {total:N2} руб.";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки деталей заказа: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }

        private void buttonClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}