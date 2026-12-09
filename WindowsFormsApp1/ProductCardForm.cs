using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace WindowsFormsApp1
{
    public partial class ProductCardForm : Form
    {
        private int article;

        // Конструктор, который принимает артикул товара
        public ProductCardForm(int articleId)
        {
            InitializeComponent();
            this.article = articleId;
            LoadProduct();
        }
        private void LoadProduct()
        {
            try
            {
                // Загружаем данные о товаре из БД
                var dt = Db.Query("SELECT name_product, descriptions, count, price, photo FROM Products WHERE article = @a",
                    new MySqlParameter("@a", article));

                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("Товар не найден!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    this.Close();
                    return;
                }

                DataRow row = dt.Rows[0];
                string name = row["name_product"].ToString();
                string desc = row["descriptions"].ToString();
                int count = Convert.ToInt32(row["count"]);
                decimal price = Convert.ToDecimal(row["price"]);
                string photoFile = row["photo"]?.ToString() ?? "";

                // Заполняем элементы на форме
                labelName.Text = name;
                labelDescription.Text = "Описание: " + desc;
                labelPrice.Text = $"Цена: {price:N2} руб.";
                labelCount.Text = $"В наличии: {count} шт.";

                // Рассчитываем скидку
                int discount = CalculateDiscount(count);
                labelDiscount.Text = discount > 0 ? $"-{discount}%" : "Без скидки";
                labelDiscount.ForeColor = discount > 0 ? Color.Red : Color.Gray;

                // Загружаем картинку
                pictureBox1.Image = LoadImage(photoFile);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товара: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }

        // Логика расчёта скидки
        private int CalculateDiscount(int count)
        {
            if (count > 1000) return 20;
            if (count > 500) return 15;
            if (count > 200) return 10;
            return 0;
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
                catch
                {
                    return LoadPlaceholder();
                }
            }
            else
            {
                return LoadPlaceholder();
            }
        }

        // Заглушка
        private Image LoadPlaceholder()
        {
            string placeholderPath = Path.Combine(Application.StartupPath, "Recuserse", "p1013.png");
            if (!File.Exists(placeholderPath))
            {
                string alt = Path.GetFullPath(Path.Combine(Application.StartupPath, "..", "Recuserse", "p1013.png"));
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
    }
}
