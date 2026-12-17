using System;
using System.Drawing;
using System.Windows.Forms;

namespace GrocerySystem
{
    public class LicenseForm : Form
    {
        private readonly bool blockedMode;
        private Label lblStatus = new Label();
        private TextBox txtMachineId = new TextBox();
        private TextBox txtLicenseKey = new TextBox();

        public LicenseForm(bool isBlockedAtStartup = false)
        {
            blockedMode = isBlockedAtStartup;
            this.Text = $"إدارة الترخيص والاشتراك - {AppConfig.ProductName}";
            this.Width = 560;
            this.Height = 470;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            Panel header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = UiTheme.DarkNav };
            Label lblTitle = new Label
            {
                Text = "🔐 تفعيل وتجديد اشتراك النظام",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 44,
                TextAlign = ContentAlignment.BottomCenter
            };
            Label lblSub = new Label
            {
                Text = "أرسل كود الجهاز للمطوّر للحصول على مفتاح التفعيل الشهري أو السنوي أو الدائم",
                ForeColor = Color.LightSteelBlue,
                Font = new Font("Segoe UI", 9F),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopCenter
            };
            header.Controls.Add(lblSub);
            header.Controls.Add(lblTitle);

            Panel card = new Panel { Left = 22, Top = 92, Width = 500, Height = 325, BackColor = Color.White, Padding = new Padding(15) };

            lblStatus = new Label
            {
                Left = 18, Top = 14, Width = 464, Height = 42,
                Font = UiTheme.BoldFont,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(241, 245, 249)
            };

            Label lMachine = new Label { Text = "كود هذا الجهاز (أرسله للمطوّر عند طلب الاشتراك):", AutoSize = true, Left = 175, Top = 70, Font = UiTheme.BoldFont, ForeColor = Color.DimGray };
            txtMachineId = new TextBox
            {
                Left = 140, Top = 96, Width = 342,
                ReadOnly = true,
                RightToLeft = RightToLeft.No,
                Font = new Font("Consolas", 12F, FontStyle.Bold),
                BackColor = Color.LightYellow,
                TextAlign = HorizontalAlignment.Center,
                Text = LicenseManager.GetMachineId()
            };
            Button btnCopyId = UiTheme.MakeButton("📋 نسخ الكود", UiTheme.Primary, 114, 30);
            btnCopyId.Left = 18; btnCopyId.Top = 95;
            btnCopyId.Click += (s, e) =>
            {
                Clipboard.SetText(txtMachineId.Text);
                MessageBox.Show("تم نسخ كود الجهاز بنجاح!", "تم النسخ");
            };

            Label lKey = new Label { Text = "أدخل مفتاح التفعيل (License Key):", AutoSize = true, Left = 260, Top = 140, Font = UiTheme.BoldFont, ForeColor = Color.DimGray };
            txtLicenseKey = new TextBox
            {
                Left = 18, Top = 166, Width = 464, Height = 68,
                Multiline = true,
                RightToLeft = RightToLeft.No,
                Font = new Font("Consolas", 10F)
            };

            Button btnActivate = UiTheme.MakeButton("✅ تفعيل الاشتراك الآن", UiTheme.Success, 225, 40);
            btnActivate.Left = 257; btnActivate.Top = 252;
            btnActivate.Click += BtnActivate_Click;

            Button btnDevGen = UiTheme.MakeButton("🛠️ مولّد مفاتيح المطور", UiTheme.Purple, 145, 40);
            btnDevGen.Left = 104; btnDevGen.Top = 252;
            btnDevGen.Click += BtnDevGen_Click;

            Button btnClose = UiTheme.MakeButton(blockedMode ? "خروج" : "إغلاق", Color.SlateGray, 80, 40);
            btnClose.Left = 18; btnClose.Top = 252;
            btnClose.Click += (s, e) =>
            {
                this.DialogResult = blockedMode ? DialogResult.Cancel : DialogResult.OK;
                this.Close();
            };

            card.Controls.AddRange(new Control[]
            {
                lblStatus, lMachine, txtMachineId, btnCopyId,
                lKey, txtLicenseKey, btnActivate, btnDevGen, btnClose
            });

            this.Controls.Add(card);
            this.Controls.Add(header);

            RefreshStatus();
        }

        private void RefreshStatus()
        {
            var lic = LicenseManager.LoadCurrentLicense();
            lblStatus.Text = lic.StatusSummary;
            lblStatus.ForeColor = lic.IsExpired ? UiTheme.Danger : UiTheme.Success;
        }

        private void BtnActivate_Click(object? sender, EventArgs e)
        {
            if (LicenseManager.ValidateAndActivate(txtLicenseKey.Text, out string msg))
            {
                RefreshStatus();
                MessageBox.Show(msg, "نجاح التفعيل", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                MessageBox.Show(msg, "فشل التفعيل", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDevGen_Click(object? sender, EventArgs e)
        {
            using var pinForm = new Form
            {
                Text = "دخول المطوّر",
                Width = 340,
                Height = 165,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                RightToLeft = RightToLeft.Yes,
                Font = UiTheme.MainFont
            };
            Label l = new Label { Text = "أدخل الرمز السري للمطوّر:", Left = 130, Top = 18, AutoSize = true, Font = UiTheme.BoldFont };
            TextBox tbPin = new TextBox { Left = 25, Top = 46, Width = 270, UseSystemPasswordChar = true, RightToLeft = RightToLeft.No };
            Button bOk = UiTheme.MakeButton("دخول", UiTheme.Purple, 120, 34);
            bOk.Left = 100; bOk.Top = 82;
            bOk.Click += (s2, e2) => { pinForm.DialogResult = DialogResult.OK; pinForm.Close(); };
            pinForm.Controls.AddRange(new Control[] { l, tbPin, bOk });
            pinForm.AcceptButton = bOk;

            if (pinForm.ShowDialog() != DialogResult.OK) return;
            if (tbPin.Text.Trim() != LicenseManager.DeveloperPin)
            {
                MessageBox.Show("الرمز السري للمطوّر غير صحيح!", "رفض الوصول", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using var gen = new KeyGeneratorDialog(txtMachineId.Text);
            if (gen.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(gen.GeneratedKey))
            {
                txtLicenseKey.Text = gen.GeneratedKey;
            }
        }
    }

    public class KeyGeneratorDialog : Form
    {
        public string GeneratedKey { get; private set; } = "";
        private TextBox txtTargetMachine = new TextBox();
        private TextBox txtStoreName = new TextBox();
        private ComboBox cmbPlan = new ComboBox();
        private TextBox txtOutputKey = new TextBox();

        public KeyGeneratorDialog(string defaultMachineId)
        {
            this.Text = "🛠️ مولّد مفاتيح التفعيل (للمطوّر فقط)";
            this.Width = 520;
            this.Height = 415;
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.White;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            Label l1 = new Label { Text = "كود جهاز العميل (أو اكتب ANY لمفتاح عام):", Left = 210, Top = 18, AutoSize = true, Font = UiTheme.BoldFont };
            txtTargetMachine = new TextBox { Left = 24, Top = 44, Width = 455, RightToLeft = RightToLeft.No, Text = defaultMachineId };

            Label l2 = new Label { Text = "اسم البقالة / السوبرماركت (العميل):", Left = 250, Top = 82, AutoSize = true, Font = UiTheme.BoldFont };
            txtStoreName = new TextBox { Left = 24, Top = 108, Width = 455, Text = AppConfig.StoreName };

            Label l3 = new Label { Text = "باقة الاشتراك / التأجير:", Left = 325, Top = 146, AutoSize = true, Font = UiTheme.BoldFont };
            cmbPlan = new ComboBox { Left = 24, Top = 172, Width = 455, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbPlan.Items.AddRange(new object[]
            {
                "اشتراك شهري (30 يوماً)",
                "اشتراك ربع سنوي (90 يوماً)",
                "اشتراك سنوي (365 يوماً)",
                "رخصة دائمة مدى الحياة (بيع نهائي)"
            });
            cmbPlan.SelectedIndex = 0;

            Button btnGen = UiTheme.MakeButton("⚡ توليد مفتاح التفعيل", UiTheme.Purple, 455, 38);
            btnGen.Left = 24; btnGen.Top = 212;
            btnGen.Click += BtnGen_Click;

            txtOutputKey = new TextBox
            {
                Left = 24, Top = 260, Width = 455, Height = 58,
                Multiline = true, ReadOnly = true, RightToLeft = RightToLeft.No,
                BackColor = Color.FromArgb(241, 245, 249),
                Font = new Font("Consolas", 9.5F)
            };

            Button btnCopyAndUse = UiTheme.MakeButton("📋 نسخ المفتاح واستخدامه", UiTheme.Success, 230, 36);
            btnCopyAndUse.Left = 249; btnCopyAndUse.Top = 328;
            btnCopyAndUse.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtOutputKey.Text)) return;
                Clipboard.SetText(txtOutputKey.Text);
                GeneratedKey = txtOutputKey.Text;
                this.DialogResult = DialogResult.OK;
                this.Close();
            };

            Button btnClose = UiTheme.MakeButton("إغلاق", Color.SlateGray, 120, 36);
            btnClose.Left = 24; btnClose.Top = 328;
            btnClose.Click += (s, e) => this.Close();

            this.Controls.AddRange(new Control[]
            {
                l1, txtTargetMachine, l2, txtStoreName, l3, cmbPlan,
                btnGen, txtOutputKey, btnCopyAndUse, btnClose
            });
        }

        private void BtnGen_Click(object? sender, EventArgs e)
        {
            int days = 30;
            bool lifetime = false;
            string planLabel = cmbPlan.Text;

            if (cmbPlan.SelectedIndex == 0) days = 30;
            else if (cmbPlan.SelectedIndex == 1) days = 90;
            else if (cmbPlan.SelectedIndex == 2) days = 365;
            else if (cmbPlan.SelectedIndex == 3) lifetime = true;

            txtOutputKey.Text = LicenseManager.GenerateKey(
                txtTargetMachine.Text,
                txtStoreName.Text,
                days,
                lifetime,
                planLabel);
        }
    }
}