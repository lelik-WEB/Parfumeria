using System;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class administrator_menu : Form
    {

        public administrator_menu()
        {
            InitializeComponent();
            InitInactivity();
        }

        private void InitInactivity()
        {
            HookActivity(this);
        }

        private void HookActivity(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c.HasChildren)
                    HookActivity(c);
            }
        }

        private void ClearSession()
        {
            Session.UserId = 0;
            Session.Login = "";
            Session.FullName = "";
            Session.RoleId = 0;
            Session.RoleName = "";
        }

        // Единый обработчик для всех кнопок, открывающих дочерние формы.
        private void OpenChildForm(Form child)
        {
            this.Hide();
            child.ShowDialog();
            this.Show();
        }

        private void button1_Click(object sender, EventArgs e) => OpenChildForm(new Users());
        private void button2_Click(object sender, EventArgs e) => OpenChildForm(new Category());
        private void button3_Click(object sender, EventArgs e) => OpenChildForm(new special_opportunities());

        private void button4_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Выйти из учётной записи?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            ClearSession();

            this.Hide();
            new Form1().ShowDialog();
            this.Close();
        }
    }
}