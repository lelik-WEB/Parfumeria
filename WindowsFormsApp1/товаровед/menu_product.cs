using System;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class menu_product : Form
    {
        // ===== АВТОБЛОКИРОВКА =====
        private Timer _inactivityTimer;
        private const int InactivityIntervalMs = 300000; // 5 минут
        // ===========================

        public menu_product()
        {
            InitializeComponent();
            InitInactivity();
        }

        private void InitInactivity()
        {
            _inactivityTimer = new Timer { Interval = InactivityIntervalMs };
            _inactivityTimer.Tick += InactivityTick;

            HookActivity(this);

            Activated += (s, e) => ResetInactivity();
            Deactivate += (s, e) => StopInactivity();
        }

        private void HookActivity(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                c.MouseMove += OnActivity;
                c.MouseClick += OnActivity;
                c.KeyDown += OnActivity;
                if (c.HasChildren)
                    HookActivity(c);
            }
        }

        private void OnActivity(object sender, EventArgs e) => ResetInactivity();
        private void OnActivity(object sender, MouseEventArgs e) => ResetInactivity();
        private void OnActivity(object sender, KeyEventArgs e) => ResetInactivity();

        private void ResetInactivity()
        {
            _inactivityTimer?.Stop();
            _inactivityTimer?.Start();
        }

        private void StopInactivity()
        {
            _inactivityTimer?.Stop();
        }

        private void InactivityTick(object sender, EventArgs e)
        {
            _inactivityTimer.Stop();

            MessageBox.Show(
                "Сессия завершена из-за неактивности.\nВойдите заново.",
                "Внимание",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            ClearSession();
            this.Hide();
            new Form1().ShowDialog();
            this.Close();
        }

        private void ClearSession()
        {
            Session.UserId = 0;
            Session.Login = "";
            Session.FullName = "";
            Session.RoleId = 0;
            Session.RoleName = "";
        }
        // ===========================

        // Заказы — переход (эта форма закрывается)
        private void button2_Click(object sender, EventArgs e)
        {
            _inactivityTimer?.Stop();
            Order f1 = new Order();
            f1.ShowDialog();
            this.Close();
        }

        // Товары — переход (эта форма закрывается)
        private void button1_Click(object sender, EventArgs e)
        {
            _inactivityTimer?.Stop();
            Products f2 = new Products();
            f2.ShowDialog();
            this.Close();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Вы уверены что хотите выйти из учётной записи?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _inactivityTimer?.Stop();
            ClearSession();

            this.Hide();
            new Form1().ShowDialog();
            this.Close();
        }
    }
}