using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace GrocerySystem
{
    public class CustomersForm : Form
    {
        private TextBox txtName = new TextBox();
        private TextBox txtPhone = new TextBox();
        private TextBox txtAddr = new TextBox();
        private ComboBox cmbCust = new ComboBox();
        private Label lblBalance = new Label();
        private TextBox txtPayAmt = new TextBox();
        private TextBox txtNotes = new TextBox();
        private DataGridView dgvLedger = new DataGridView();

        public CustomersForm()
        {
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 85));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // إضافة زبون جديد
            FlowLayoutPanel addBar = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 20, 10, 10), Margin = new Padding(0, 0, 0, 8) };
            txtName.Width = 180; txtPhone.Width = 130; txtAddr.Width = 160;
            Button btnAdd = UiTheme.MakeButton("➕ تسجيل زبون جديد", UiTheme.Primary, 160, 34);
            btnAdd.Click += BtnAdd_Click;

            addBar.Controls.AddRange(new Control[]
            {
                MakeLbl("اسم الزبون:"), txtName,
                MakeLbl("الهاتف:"), txtPhone,
                MakeLbl("العنوان:"), txtAddr,
                btnAdd
            });

            // إدارة الديون والتسديد
            Panel manageCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(10), Margin = new Padding(0, 0, 0, 8) };

            FlowLayoutPanel row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, FlowDirection = FlowDirection.RightToLeft };
            cmbCust = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id" };
            cmbCust.SelectedIndexChanged += (s, e) => LoadLedger();

            lblBalance = new Label { Text = "الرصيد المتبقي: 0.00", AutoSize = true, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = UiTheme.Danger, Padding = new Padding(20, 5, 20, 0) };
            Button btnPrint = UiTheme.MakeButton("🖨️ طباعة / PDF كشف حساب", UiTheme.Purple, 210, 34);
            btnPrint.Click += BtnPrint_Click;
            row1.Controls.AddRange(new Control[] { MakeLbl("اختر الزبون:"), cmbCust, lblBalance, btnPrint });

            FlowLayoutPanel row2 = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft };
            txtPayAmt.Width = 120;
            txtNotes.Width = 240; txtNotes.Text = "دفعة نقدية من الحساب";
            Button btnPay = UiTheme.MakeButton("💵 تسجيل دفعة تسديد", UiTheme.Success, 175, 34);
            btnPay.Click += BtnPay_Click;
            row2.Controls.AddRange(new Control[] { MakeLbl("مبلغ التسديد:"), txtPayAmt, MakeLbl("ملاحظة:"), txtNotes, btnPay });

            manageCard.Controls.Add(row2);
            manageCard.Controls.Add(row1);

            dgvLedger.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvLedger);

            root.Controls.Add(addBar, 0, 0);
            root.Controls.Add(manageCard, 0, 1);
            root.Controls.Add(dgvLedger, 0, 2);
            this.Controls.Add(root);

            LoadCustomers();
        }

        private Label MakeLbl(string t) => new Label { Text = t, AutoSize = true, Font = UiTheme.BoldFont, Padding = new Padding(8, 7, 4, 0) };

        private void LoadCustomers()
        {
            var t = DatabaseHelper.Db.Tables["Customers"]!;
            DataTable dt = new DataTable();
            dt.Columns.Add("Id", typeof(int));
            dt.Columns.Add("Name", typeof(string));
            foreach (DataRow r in t.Rows) dt.Rows.Add(r["Id"], r["Name"]);
            cmbCust.DataSource = dt;
            LoadLedger();
        }

        private void BtnAdd_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("أدخل اسم الزبون أولاً.", "تنبيه");
                return;
            }
            DatabaseHelper.Db.Tables["Customers"]!.Rows.Add(null, txtName.Text.Trim(), txtPhone.Text.Trim(), txtAddr.Text.Trim());
            DatabaseHelper.Save();
            txtName.Clear(); txtPhone.Clear(); txtAddr.Clear();
            LoadCustomers();
            MessageBox.Show("تم تسجيل الزبون بنجاح!", "نجاح");
        }

        private void LoadLedger()
        {
            if (cmbCust.SelectedValue == null || cmbCust.SelectedValue is DataRowView)
            {
                dgvLedger.DataSource = null;
                lblBalance.Text = "الرصيد المتبقي: 0.00";
                return;
            }

            int cid = Convert.ToInt32(cmbCust.SelectedValue);
            string curr = DatabaseHelper.GetSetting("Currency", "ريال");
            DataTable dt = new DataTable();
            dt.Columns.Add("الرقم", typeof(int));
            dt.Columns.Add("نوع الحركة");
            dt.Columns.Add("المبلغ", typeof(double));
            dt.Columns.Add("التفاصيل");
            dt.Columns.Add("التاريخ والوقت");

            var rows = DatabaseHelper.Db.Tables["CustomerLedger"]!.AsEnumerable()
                .Where(r => Convert.ToInt32(r["CustomerId"]) == cid)
                .OrderByDescending(r => Convert.ToInt32(r["Id"]));

            foreach (var r in rows)
                dt.Rows.Add(r["Id"], r["TransactionType"], r["Amount"], r["Notes"], r["TransDate"]);

            dgvLedger.DataSource = dt;
            double bal = DatabaseHelper.GetCustomerBalance(cid);
            lblBalance.Text = $"الرصيد المتبقي عليه: {bal:N2} {curr}";
        }

        private void BtnPay_Click(object? sender, EventArgs e)
        {
            if (cmbCust.SelectedValue == null || cmbCust.SelectedValue is DataRowView || !double.TryParse(txtPayAmt.Text, out double amt) || amt <= 0)
            {
                MessageBox.Show("اختر زبوناً وأدخل مبلغ تسديد صحيحاً.", "تنبيه");
                return;
            }

            int cid = Convert.ToInt32(cmbCust.SelectedValue);
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            DatabaseHelper.Db.Tables["CustomerLedger"]!.Rows.Add(null, cid, "تسديد", amt, txtNotes.Text.Trim(), now);
            DatabaseHelper.Save();
            txtPayAmt.Clear();
            LoadLedger();
            MessageBox.Show("تم تسجيل دفعة التسديد وخصمها من الدين بنجاح!", "نجاح");
        }

        private void BtnPrint_Click(object? sender, EventArgs e)
        {
            if (cmbCust.SelectedValue == null || cmbCust.SelectedValue is DataRowView) return;
            DataTable? dt = dgvLedger.DataSource as DataTable;
            if (dt == null || dt.Rows.Count == 0)
            {
                MessageBox.Show("لا توجد حركات مسجلة لهذا الزبون.", "تنبيه");
                return;
            }

            string curr = DatabaseHelper.GetSetting("Currency", "ريال");
            string store = DatabaseHelper.GetSetting("StoreName", "السوبر ماركت");
            double debt = 0, paid = 0;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"========== كشف حساب زبون - {store} ==========");
            sb.AppendLine($"اسم الزبون: {cmbCust.Text}");
            sb.AppendLine($"تاريخ الاستخراج: {DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine("--------------------------------------------------");

            foreach (DataRow r in dt.Rows)
            {
                double a = Convert.ToDouble(r["المبلغ"]);
                string type = r["نوع الحركة"]?.ToString() ?? "";
                if (type == "دين") debt += a; else paid += a;
                sb.AppendLine($"[{r["التاريخ والوقت"]}] | {type} | {a:N2} {curr} | {r["التفاصيل"]}");
            }

            sb.AppendLine("--------------------------------------------------");
            sb.AppendLine($"إجمالي الديون: {debt:N2} {curr}");
            sb.AppendLine($"إجمالي التسديدات: {paid:N2} {curr}");
            sb.AppendLine($"الصافي المتبقي على الزبون: {(debt - paid):N2} {curr}");

            DatabaseHelper.PrintTextDocument($"كشف حساب {cmbCust.Text}", sb.ToString());
        }
    }
}