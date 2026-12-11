using System;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class administrator_menu : Form
    {
        // БЛОКИРОВКА 
        private Timer _inactivityTimer;
        private int _inactivityIntervalMs;

        public administrator_menu()
        {
            InitializeComponent();
            InitInactivity();

            // Если база только что создана — блокируем кнопки
            if (Session.IsNewDatabase)
            {
                button1.Enabled = false; // Пользователи
                button2.Enabled = false; // Категории
            }
        }

        private void InitInactivity()
        {
            int timeoutSeconds = 30;
            string configValue = System.Configuration.ConfigurationManager.AppSettings["inactivityTimeoutSeconds"];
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

        private void OpenChildForm(Form child)
        {
            StopInactivity();
            this.Hide();
            child.ShowDialog();
            this.Show();
            ResetInactivity();
        }

        private void button1_Click(object sender, EventArgs e) => OpenChildForm(new Users());
        private void button2_Click(object sender, EventArgs e) => OpenChildForm(new Category());
        private void button3_Click(object sender, EventArgs e) => OpenChildForm(new special_opportunities());

        private void button4_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Выйти из учётной записи?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _inactivityTimer?.Stop();
            ClearSession();
            Session.IsNewDatabase = false; // Сбрасываем флаг
            Form1 f1 = new Form1();
            f1.ShowDialog();
            this.Hide();
        }
    }
}