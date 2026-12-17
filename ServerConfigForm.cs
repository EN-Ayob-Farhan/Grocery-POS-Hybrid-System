using System;
using System.Drawing;
using System.Windows.Forms;

namespace GrocerySystem
{
    public class ServerConfigForm : Form
    {
        private RadioButton rbOffline = new RadioButton();
        private RadioButton rbOnline = new RadioButton();
        private TextBox txtServer = new TextBox();
        private TextBox txtDatabase = new TextBox();
        private CheckBox chkWinAuth = new CheckBox();
        private TextBox txtSqlUser = new TextBox();
        private TextBox txtSqlPass = new TextBox();
        private Label lblStatus = new Label();

        public ServerConfigForm()
        {
            this.Text = $"إعدادات الاتصال بقاعدة البيانات - {AppConfig.ProductName}";
            this.Width = 540;
            this.Height = 505;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            Panel header = new Panel { Dock = DockStyle.Top, Height = 75, BackColor = UiTheme.DarkNav };
            Label lblTitle = new Label
            {
                Text = "⚙️ إعدادات السيرفر (أوفلاين / أونلاين)",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 42,
                TextAlign = ContentAlignment.BottomCenter
            };
            Label lblSub = new Label
            {
                Text = "اختر التشغيل المحلي بدون إنترنت أو الربط بسيرفر شبكة / سحابي",
                ForeColor = Color.LightSteelBlue,
                Font = new Font("Segoe UI", 9F),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopCenter
            };
            header.Controls.Add(lblSub);
            header.Controls.Add(lblTitle);

            Panel body = new Panel { Left = 22, Top = 90, Width = 480, Height = 360, BackColor = Color.White, Padding = new Padding(15) };

            rbOffline.Text = "🟢 الوضع المحلي (Offline — يعمل بدون إنترنت على هذا الجهاز)";
            rbOffline.Font = UiTheme.BoldFont;
            rbOffline.AutoSize = true;
            rbOffline.Left = 20; rbOffline.Top = 14;
            rbOffline.CheckedChanged += ModeChanged;

            rbOnline.Text = "🌐 الوضع الشبكي / الأونلاين (Online / LAN — ربط فروع وكاشيرات)";
            rbOnline.Font = UiTheme.BoldFont;
            rbOnline.AutoSize = true;
            rbOnline.Left = 20; rbOnline.Top = 44;
            rbOnline.CheckedChanged += ModeChanged;

            Label l1 = new Label { Text = "اسم السيرفر أو IP (محلي: . أو .\\SQLEXPRESS | أونلاين: 192.168.1.10,1433):", AutoSize = true, Left = 20, Top = 82, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = Color.DimGray };
            txtServer.Left = 20; txtServer.Top = 104; txtServer.Width = 440; txtServer.RightToLeft = RightToLeft.No;

            Label l2 = new Label { Text = "اسم قاعدة البيانات (Database Name):", AutoSize = true, Left = 20, Top = 138, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = Color.DimGray };
            txtDatabase.Left = 20; txtDatabase.Top = 160; txtDatabase.Width = 440; txtDatabase.RightToLeft = RightToLeft.No;

            chkWinAuth.Text = "استخدام مصادقة ويندوز التلقائية (Windows Authentication — للأوفلاين)";
            chkWinAuth.AutoSize = true;
            chkWinAuth.Left = 20; chkWinAuth.Top = 194;
            chkWinAuth.CheckedChanged += (s, e) => ToggleSqlCredentials();

            Label l3 = new Label { Text = "اسم مستخدم SQL (مثل sa):", AutoSize = true, Left = 250, Top = 224, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = Color.DimGray };
            txtSqlUser.Left = 250; txtSqlUser.Top = 246; txtSqlUser.Width = 210; txtSqlUser.RightToLeft = RightToLeft.No;

            Label l4 = new Label { Text = "كلمة مرور SQL:", AutoSize = true, Left = 20, Top = 224, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = Color.DimGray };
            txtSqlPass.Left = 20; txtSqlPass.Top = 246; txtSqlPass.Width = 210; txtSqlPass.RightToLeft = RightToLeft.No;
            txtSqlPass.UseSystemPasswordChar = true;

            lblStatus.Left = 20; lblStatus.Top = 282; lblStatus.Width = 440; lblStatus.Height = 24;
            lblStatus.Font = UiTheme.BoldFont;
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;

            Button btnTest = UiTheme.MakeButton("🔌 اختبار الاتصال", UiTheme.Primary, 145, 38);
            btnTest.Left = 315; btnTest.Top = 312;
            btnTest.Click += BtnTest_Click;

            Button btnSave = UiTheme.MakeButton("💾 حفظ والاتصال", UiTheme.Success, 155, 38);
            btnSave.Left = 150; btnSave.Top = 312;
            btnSave.Click += BtnSave_Click;

            Button btnCancel = UiTheme.MakeButton("إلغاء", Color.SlateGray, 120, 38);
            btnCancel.Left = 20; btnCancel.Top = 312;
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            body.Controls.AddRange(new Control[]
            {
                rbOffline, rbOnline, l1, txtServer, l2, txtDatabase,
                chkWinAuth, l3, txtSqlUser, l4, txtSqlPass, lblStatus,
                btnTest, btnSave, btnCancel
            });

            this.Controls.Add(body);
            this.Controls.Add(header);

            LoadCurrentValues();
        }

        private void LoadCurrentValues()
        {
            var cfg = AppConfig.Load();
            rbOnline.Checked = cfg.Mode == "Online";
            rbOffline.Checked = cfg.Mode != "Online";
            txtServer.Text = string.IsNullOrWhiteSpace(cfg.ServerName) ? "." : cfg.ServerName;
            txtDatabase.Text = string.IsNullOrWhiteSpace(cfg.DatabaseName) ? "GroceryDB" : cfg.DatabaseName;
            chkWinAuth.Checked = cfg.UseWindowsAuth;
            txtSqlUser.Text = cfg.SqlUsername;
            txtSqlPass.Text = AppConfig.Decrypt(cfg.EncryptedPassword);
            ToggleSqlCredentials();
        }

        private void ModeChanged(object? sender, EventArgs e)
        {
            if (rbOffline.Checked)
            {
                chkWinAuth.Checked = true;
                if (string.IsNullOrWhiteSpace(txtServer.Text) || txtServer.Text.Contains(","))
                    txtServer.Text = ".";
            }
            else if (rbOnline.Checked)
            {
                chkWinAuth.Checked = false;
                if (txtServer.Text == "." || txtServer.Text == @".\SQLEXPRESS")
                    txtServer.Text = "192.168.1.100,1433";
            }
            ToggleSqlCredentials();
        }

        private void ToggleSqlCredentials()
        {
            bool needSqlLogin = !chkWinAuth.Checked;
            txtSqlUser.Enabled = needSqlLogin;
            txtSqlPass.Enabled = needSqlLogin;
        }

        private ConnectionSettings BuildFromInputs()
        {
            return new ConnectionSettings
            {
                Mode = rbOnline.Checked ? "Online" : "Offline",
                ServerName = txtServer.Text.Trim(),
                DatabaseName = string.IsNullOrWhiteSpace(txtDatabase.Text) ? "GroceryDB" : txtDatabase.Text.Trim(),
                UseWindowsAuth = chkWinAuth.Checked,
                SqlUsername = txtSqlUser.Text.Trim(),
                EncryptedPassword = AppConfig.Encrypt(txtSqlPass.Text)
            };
        }

        private void BtnTest_Click(object? sender, EventArgs e)
        {
            lblStatus.ForeColor = UiTheme.Warning;
            lblStatus.Text = "⏳ جاري اختبار الاتصال بالسيرفر...";
            Application.DoEvents();

            var cfg = BuildFromInputs();
            if (AppConfig.TestConnection(cfg, out string err))
            {
                lblStatus.ForeColor = UiTheme.Success;
                lblStatus.Text = "✅ تم الاتصال بقاعدة البيانات بنجاح!";
            }
            else
            {
                lblStatus.ForeColor = UiTheme.Danger;
                lblStatus.Text = "❌ فشل الاتصال بالسيرفر.";
                MessageBox.Show($"تعذر الاتصال بالسيرفر:\n\n{err}", "فشل الاختبار", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            var cfg = BuildFromInputs();
            lblStatus.ForeColor = UiTheme.Warning;
            lblStatus.Text = "⏳ جاري التحقق من الاتصال والحفظ...";
            Application.DoEvents();

            if (!AppConfig.TestConnection(cfg, out string err))
            {
                lblStatus.ForeColor = UiTheme.Danger;
                lblStatus.Text = "❌ لا يمكن الحفظ قبل نجاح الاتصال.";
                MessageBox.Show($"تأكد من بيانات السيرفر أولاً:\n\n{err}", "خطأ اتصال", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            AppConfig.Save(cfg);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}