using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace WindowsFormsApp1
{
    public partial class Category : Form
    {
        private int selectedCategoryId = 0;
        private string originalCategoryName = ""; // Храним исходное название

        public Category()
        {
            InitializeComponent();
        }

        private void Category_Load_1(object sender, EventArgs e)
        {
            label9.Text = Session.FullName;
            label10.Text = Session.RoleName;

            // Настройка таблицы для красоты (чтобы не было пустых строк и выделялась вся строка)
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.ReadOnly = true;

            LoadCategories();
        }

        private void LoadCategories()
        {
            dataGridView1.DataSource = Db.Query(
                @"SELECT id_Category AS 'ID', name AS 'Наименование категории' 
                  FROM Categories ORDER BY name ASC");

            if (dataGridView1.Columns.Contains("ID"))
                dataGridView1.Columns["ID"].Visible = false;

            label8.Text = dataGridView1.RowCount.ToString();
        }

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dataGridView1.Rows[e.RowIndex];
            if (row.Cells[0].Value == null || row.Cells[0].Value == DBNull.Value) return;

            selectedCategoryId = Convert.ToInt32(row.Cells[0].Value);

            // Запоминаем оригинальное имя и выводим его в поле
            originalCategoryName = row.Cells[1].Value?.ToString() ?? "";
            textBox1.Text = originalCategoryName;
        }

        // ДОБАВЛЕНИЕ
        private void button1_Click(object sender, EventArgs e)
        {
            string name = textBox1.Text.Trim();

            if (!ValidateName(name, out string err))
            {
                MessageBox.Show(err, "Ошибка валидации", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Db.Execute("INSERT INTO Categories (name) VALUES (@n)", new MySqlParameter("@n", name));
                MessageBox.Show("Категория добавлена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadCategories();
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1062)
                    MessageBox.Show("Такая категория уже существует!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    MessageBox.Show("Ошибка БД: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // РЕДАКТИРОВАНИЕ
        private void button2_Click(object sender, EventArgs e)
        {
            if (selectedCategoryId == 0)
            {
                MessageBox.Show("Выберите категорию в таблице!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string name = textBox1.Text.Trim();

            // Проверка: изменилось ли название?
            if (name == originalCategoryName)
            {
                MessageBox.Show("Вы не внесли изменений.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!ValidateName(name, out string err))
            {
                MessageBox.Show(err, "Ошибка валидации", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Db.Execute("UPDATE Categories SET name=@n WHERE id_Category=@id",
                    new MySqlParameter("@n", name),
                    new MySqlParameter("@id", selectedCategoryId));

                MessageBox.Show("Изменения сохранены!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadCategories();
            }
            catch (MySqlException ex)
            {
                if (ex.Number == 1062)
                    MessageBox.Show("Такая категория уже существует!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    MessageBox.Show("Ошибка БД: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // УДАЛЕНИЕ
        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedCategoryId == 0)
            {
                MessageBox.Show("Выберите категорию в таблице!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string name = textBox1.Text.Trim();

            if (MessageBox.Show($"Удалить категорию «{name}»?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                Db.Execute("DELETE FROM Categories WHERE id_Category=@id", new MySqlParameter("@id", selectedCategoryId));
                MessageBox.Show("Категория удалена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadCategories();
            }
            catch (MySqlException)
            {
                MessageBox.Show("Нельзя удалить: категория используется в товарах!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ВЫХОД
        private void button4_Click(object sender, EventArgs e)
        {
            this.Hide();
            new administrator_menu().ShowDialog();
            this.Show();
        }

        // ВАЛИДАЦИЯ
        private bool ValidateName(string name, out string err)
        {
            err = "";
            if (string.IsNullOrWhiteSpace(name))
            {
                err = "Введите название категории!";
                return false;
            }
            if (name.Length < 3 || name.Length > 50)
            {
                err = "Название категории: длина от 3 до 50 символов.";
                return false;
            }
            if (!System.Text.RegularExpressions.Regex.IsMatch(name, @"^[А-Яа-яЁёa-zA-Z\s\-]+$"))
            {
                err = "Название должно содержать только буквы, пробелы и дефисы!";
                return false;
            }
            return true;
        }

        // ОЧИСТКА
        private void ClearFields()
        {
            textBox1.Clear();
            selectedCategoryId = 0;
            originalCategoryName = "";
            textBox1.Focus();
        }

        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем управляющие клавиши (Backspace, Delete, стрелки и др.)
            if (char.IsControl(e.KeyChar))
                return;

            // Разрешаем только русские буквы и пробел
            string ch = e.KeyChar.ToString();
            if (!System.Text.RegularExpressions.Regex.IsMatch(ch, @"[А-Яа-яЁё ]"))
            {
                e.Handled = true; // запрещаем ввод любого другого символа
            }
        }
    }
}