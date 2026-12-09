using System;
using System.Configuration;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class menu_product : Form
    {
        // БЛОКИРОВКА 
        private Timer _inactivityTimer;
        private int _inactivityIntervalMs;

        public menu_product()
        {
            InitializeComponent();
            InitInactivity();
        }
        private void InitInactivity()
        {
            // Читаем время бездействия из App.config (по умолчанию 30 секунд)
            int timeoutSeconds = 30;
            string configValue = ConfigurationManager.AppSettings["inactivityTimeoutSeconds"];
            if (!string.IsNullOrEmpty(configValue) && int.TryParse(configValue, out int parsed))
            {
                timeoutSeconds = parsed;
            }

            _inactivityIntervalMs = timeoutSeconds * 1000;

            _inactivityTimer = new Timer { Interval = _inactivityIntervalMs };
            _inactivityTimer.Tick += InactivityTick;

            HookActivity(this);

            Activated += (s, e) => ResetInactivity();
            Deactivate += (s, e) => StopInactivity();
        }

        private void HookActivity(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                c.MouseMove += OnActivity;   // <-- Движение мыши
                c.MouseClick += OnActivity;  // <-- Клик мыши
                c.KeyDown += OnActivity;     // <-- Нажатие клавиши
                if (c.HasChildren)
                    HookActivity(c);         // <-- Рекурсия для вложенных элементов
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

        //  метод InactivityTick 
        private void InactivityTick(object sender, EventArgs e)
        {
            _inactivityTimer.Stop();

            MessageBox.Show(
                "Система заблокирована из-за бездействия.\nВойдите заново.",
                "Блокировка",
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