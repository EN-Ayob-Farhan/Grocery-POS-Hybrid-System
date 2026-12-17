using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GrocerySystem
{
    public class LoginForm : Form
    {
        private TextBox txtUser = new TextBox();
        private TextBox txtPass = new TextBox();
        private CheckBox chkShow = new CheckBox();
        private Label lblLogo = new Label();
        private Label lblMode = new Label();
        private Button btnLogin = UiTheme.MakeButton("🔓 دخول للنظام", UiTheme.Primary, 290, 42);
        private Button btnServer = UiTheme.MakeButton("⚙️ إعدادات السيرفر (أوفلاين / أونلاين)", UiTheme.DarkNav, 290, 36);
        private Button btnExit = UiTheme.MakeButton("❌ خروج", UiTheme.Danger, 290, 34);

        public LoginForm()
        {
            this.Text = $"تسجيل الدخول - {AppConfig.ProductName}";
            this.Width = 440;
            this.Height = 525;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            Panel header = new Panel { Dock = DockStyle.Top, Height = 112, BackColor = UiTheme.DarkNav };
            lblLogo = new Label
            {
                Text = "🛒 " + AppConfig.StoreName,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14.5F, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 54,
                TextAlign = ContentAlignment.BottomCenter
            };
            Label lblSub = new Label
            {
                Text = AppConfig.DefaultTagline,
                ForeColor = Color.LightSteelBlue,
                Font = new Font("Segoe UI", 9F),
                Dock = DockStyle.Top,
                Height = 26,
                TextAlign = ContentAlignment.MiddleCenter
            };
            lblMode = new Label
            {
                Text = AppConfig.CurrentModeBadge,
                ForeColor = AppConfig.Current.Mode == "Online" ? Color.DeepSkyBlue : Color.LightGreen,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopCenter
            };
            header.Controls.Add(lblMode);
            header.Controls.Add(lblSub);
            header.Controls.Add(lblLogo);

            Panel card = new Panel
            {
                BackColor = Color.White,
                Width = 350,
                Height = 335,
                Left = 36,
                Top = 128
            };

            Label l1 = new Label { Text = "اسم المستخدم:", AutoSize = true, Left = 225, Top = 18, Font = UiTheme.BoldFont };
            txtUser.Left = 30; txtUser.Top = 44; txtUser.Width = 290; txtUser.Font = new Font("Segoe UI", 11F);
            txtUser.Text = "admin";

            Label l2 = new Label { Text = "كلمة المرور:", AutoSize = true, Left = 240, Top = 82, Font = UiTheme.BoldFont };
            txtPass.Left = 30; txtPass.Top = 108; txtPass.Width = 290; txtPass.Font = new Font("Segoe UI", 11F);
            txtPass.UseSystemPasswordChar = true;
            txtPass.Text = "1234";

            chkShow.Text = "إظهار كلمة المرور";
            chkShow.AutoSize = true;
            chkShow.Left = 190; chkShow.Top = 142;
            chkShow.CheckedChanged += (s, e) => txtPass.UseSystemPasswordChar = !chkShow.Checked;

            btnLogin.Left = 30; btnLogin.Top = 174;
            btnLogin.Click += BtnLogin_Click;

            btnServer.Left = 30; btnServer.Top = 224;
            btnServer.Click += BtnServer_Click;

            btnExit.Left = 30; btnExit.Top = 268;
            btnExit.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            card.Controls.AddRange(new Control[] { l1, txtUser, l2, txtPass, chkShow, btnLogin, btnServer, btnExit });

            Label lblHint = new Label
            {
                Text = "مدير (admin / 1234)  |  كاشير (cashier / 1234)",
                Dock = DockStyle.Bottom,
                Height = 26,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5F)
            };

            this.Controls.Add(card);
            this.Controls.Add(header);
            this.Controls.Add(lblHint);
            this.AcceptButton = btnLogin;
        }

        private void BtnServer_Click(object? sender, EventArgs e)
        {
            using var frm = new ServerConfigForm();
            if (frm.ShowDialog() == DialogResult.OK)
            {
                DatabaseHelper.ReconnectFromConfig();
                lblLogo.Text = "🛒 " + AppConfig.StoreName;
                lblMode.Text = AppConfig.CurrentModeBadge;
                lblMode.ForeColor = AppConfig.Current.Mode == "Online" ? Color.DeepSkyBlue : Color.LightGreen;
                MessageBox.Show("تم تحديث الاتصال بالسيرفر وإعادة تحميل البيانات بنجاح!", "نجاح");
            }
        }

        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            string u = txtUser.Text.Trim();
            string p = txtPass.Text.Trim();

            var users = DatabaseHelper.Db.Tables["Users"]!;
            var found = users.AsEnumerable().FirstOrDefault(r =>
                string.Equals(r["Username"]?.ToString(), u, StringComparison.OrdinalIgnoreCase) &&
                r["Password"]?.ToString() == p);

            if (found == null)
            {
                MessageBox.Show("اسم المستخدم أو كلمة المرور غير صحيحة!", "خطأ في الدخول", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtPass.SelectAll();
                txtPass.Focus();
                return;
            }

            DatabaseHelper.CurrentUser = new UserSession
            {
                Id = Convert.ToInt32(found["Id"]),
                Username = found["Username"]?.ToString() ?? "",
                FullName = found["FullName"]?.ToString() ?? "",
                Role = found["Role"]?.ToString() ?? "كاشير"
            };

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}