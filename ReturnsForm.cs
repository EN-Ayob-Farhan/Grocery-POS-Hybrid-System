using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace GrocerySystem
{
    public class ReturnsForm : Form
    {
        private DataGridView dgvSales = new DataGridView();
        private DataGridView dgvItems = new DataGridView();
        private DataGridView dgvLog = new DataGridView();
        private TextBox txtReturnQty = new TextBox();
        private ComboBox cmbReturnType = new ComboBox();
        private Label lblSelectedInfo = new Label();
        private int? selectedSaleId = null;
        private int? selectedItemId = null;

        public ReturnsForm()
        {
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            TabControl tabs = new TabControl { Dock = DockStyle.Fill };

            // التبويب الأول: تنفيذ مرتجع
            TabPage tabProcess = new TabPage("↩️ تنفيذ مرتجع أو استبدال") { BackColor = UiTheme.BgLight, Padding = new Padding(8) };

            FlowLayoutPanel actionBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, BackColor = Color.White, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8, 12, 8, 8) };
            lblSelectedInfo = new Label { Text = "اختر فاتورة ثم صنفاً من الجداول بالأسفل...", AutoSize = true, Font = UiTheme.BoldFont, ForeColor = UiTheme.Primary, Padding = new Padding(10, 6, 4, 0) };
            txtReturnQty = new TextBox { Width = 70, Text = "1" };
            cmbReturnType = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbReturnType.Items.AddRange(new object[] { "استرجاع نقدي للزبون", "استبدال بصنف آخر (إعادة للمخزون)" });
            cmbReturnType.SelectedIndex = 0;

            Button btnDo = UiTheme.MakeButton("✅ تنفيذ الإرجاع وتحديث المخزون", UiTheme.Warning, 230, 34);
            btnDo.Click += BtnDo_Click;

            actionBar.Controls.AddRange(new Control[]
            {
                lblSelectedInfo,
                new Label { Text = "الكمية المرتجعة:", AutoSize = true, Padding = new Padding(10, 6, 2, 0), Font = UiTheme.BoldFont },
                txtReturnQty,
                new Label { Text = "النوع:", AutoSize = true, Padding = new Padding(10, 6, 2, 0), Font = UiTheme.BoldFont },
                cmbReturnType,
                btnDo
            });

            TableLayoutPanel grids = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 8, 0, 0) };
            grids.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grids.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            dgvSales.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvSales);
            dgvSales.CellClick += DgvSales_CellClick;

            dgvItems.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvItems);
            dgvItems.CellClick += DgvItems_CellClick;

            grids.Controls.Add(WrapGrid("2️⃣ أصناف الفاتورة المحددة (اختر الصنف المراد إرجاعه):", dgvItems), 0, 0);
            grids.Controls.Add(WrapGrid("1️⃣ الفواتير الأخيرة (اختر الفاتورة أولاً):", dgvSales), 1, 0);

            tabProcess.Controls.Add(grids);
            tabProcess.Controls.Add(actionBar);

            // التبويب الثاني: سجل المرتجعات
            TabPage tabLog = new TabPage("📋 سجل المرتجعات السابقة") { BackColor = UiTheme.BgLight, Padding = new Padding(8) };
            dgvLog.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvLog);
            tabLog.Controls.Add(dgvLog);

            tabs.TabPages.Add(tabProcess);
            tabs.TabPages.Add(tabLog);
            this.Controls.Add(tabs);

            LoadSales();
            LoadReturnsLog();
        }

        private Panel WrapGrid(string title, DataGridView g)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(5), Padding = new Padding(6) };
            Label l = new Label { Text = title, Dock = DockStyle.Top, Height = 30, Font = UiTheme.BoldFont, ForeColor = UiTheme.DarkNav };
            p.Controls.Add(g);
            p.Controls.Add(l);
            return p;
        }

        private void LoadSales()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("Id", typeof(int));
            dt.Columns.Add("رقم الفاتورة");
            dt.Columns.Add("العميل");
            dt.Columns.Add("الإجمالي", typeof(double));
            dt.Columns.Add("طريقة الدفع");
            dt.Columns.Add("التاريخ");

            var rows = DatabaseHelper.Db.Tables["Sales"]!.AsEnumerable().OrderByDescending(r => Convert.ToInt32(r["Id"]));
            foreach (var r in rows)
                dt.Rows.Add(r["Id"], r["InvoiceNo"], r["CustomerName"], r["Total"], r["PaymentMethod"], r["SaleDate"]);

            dgvSales.DataSource = dt;
            if (dgvSales.Columns.Contains("Id")) dgvSales.Columns["Id"].Visible = false;
        }

        private void DgvSales_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            selectedSaleId = Convert.ToInt32(dgvSales.Rows[e.RowIndex].Cells["Id"].Value);
            selectedItemId = null;
            LoadSaleItems(selectedSaleId.Value);
        }

        private void LoadSaleItems(int saleId)
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("ItemId", typeof(int));
            dt.Columns.Add("الصنف");
            dt.Columns.Add("الوحدة");
            dt.Columns.Add("الكمية", typeof(int));
            dt.Columns.Add("السعر", typeof(double));
            dt.Columns.Add("الإجمالي", typeof(double));

            var rows = DatabaseHelper.Db.Tables["SaleItems"]!.AsEnumerable()
                .Where(r => Convert.ToInt32(r["SaleId"]) == saleId && Convert.ToInt32(r["Quantity"]) > 0);
            foreach (var r in rows)
                dt.Rows.Add(r["Id"], r["ProductName"], r["Unit"], r["Quantity"], r["UnitPrice"], r["LineTotal"]);

            dgvItems.DataSource = dt;
            if (dgvItems.Columns.Contains("ItemId")) dgvItems.Columns["ItemId"].Visible = false;
        }

        private void DgvItems_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            selectedItemId = Convert.ToInt32(dgvItems.Rows[e.RowIndex].Cells["ItemId"].Value);
            string pName = dgvItems.Rows[e.RowIndex].Cells["الصنف"].Value?.ToString() ?? "";
            lblSelectedInfo.Text = $"المحدد للإرجاع: {pName}";
        }

        private void BtnDo_Click(object? sender, EventArgs e)
        {
            if (!selectedSaleId.HasValue || !selectedItemId.HasValue || !int.TryParse(txtReturnQty.Text, out int retQty) || retQty <= 0)
            {
                MessageBox.Show("اختر فاتورة ثم اختر صنفاً وأدخل كمية مرتجعة صحيحة.", "تنبيه");
                return;
            }

            var itemRow = DatabaseHelper.Db.Tables["SaleItems"]!.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["Id"]) == selectedItemId.Value);
            var saleRow = DatabaseHelper.Db.Tables["Sales"]!.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["Id"]) == selectedSaleId.Value);
            if (itemRow == null || saleRow == null) return;

            int soldQty = Convert.ToInt32(itemRow["Quantity"]);
            if (retQty > soldQty)
            {
                MessageBox.Show($"الكمية المرتجعة ({retQty}) أكبر من المتبقية في الفاتورة ({soldQty})!", "تنبيه");
                return;
            }

            int prodId = Convert.ToInt32(itemRow["ProductId"]);
            string prodName = itemRow["ProductName"]?.ToString() ?? "";
            double uPrice = Convert.ToDouble(itemRow["UnitPrice"]);
            double uCost = Convert.ToDouble(itemRow["CostPrice"]);
            double refund = uPrice * retQty;
            double costRed = uCost * retQty;

            // إعادة للمخزون
            var prod = DatabaseHelper.Db.Tables["Products"]!.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["Id"]) == prodId);
            if (prod != null) prod["Quantity"] = Convert.ToInt32(prod["Quantity"]) + retQty;

            // تعديل سطر الفاتورة ورأس الفاتورة
            itemRow["Quantity"] = soldQty - retQty;
            itemRow["LineTotal"] = Math.Max(0, Convert.ToDouble(itemRow["LineTotal"]) - refund);

            saleRow["Total"] = Math.Max(0, Convert.ToDouble(saleRow["Total"]) - refund);
            saleRow["TotalCost"] = Math.Max(0, Convert.ToDouble(saleRow["TotalCost"]) - costRed);
            saleRow["Profit"] = Convert.ToDouble(saleRow["Total"]) - Convert.ToDouble(saleRow["TotalCost"]);

            // تسجيل المرتجع
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            DatabaseHelper.Db.Tables["Returns"]!.Rows.Add(null, selectedSaleId.Value, saleRow["InvoiceNo"], prodId, prodName, retQty, refund, cmbReturnType.Text, now, DatabaseHelper.CurrentUser.FullName);

            DatabaseHelper.Save();
            LoadSales();
            LoadSaleItems(selectedSaleId.Value);
            LoadReturnsLog();
            txtReturnQty.Text = "1";
            MessageBox.Show($"تم تنفيذ الإرجاع بنجاح! أعيدت {retQty} للمخزون وخصم مبلغ {refund:N2}.", "نجاح");
        }

        private void LoadReturnsLog()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("رقم الفاتورة");
            dt.Columns.Add("الصنف");
            dt.Columns.Add("الكمية المرتجعة", typeof(int));
            dt.Columns.Add("المبلغ المسترد", typeof(double));
            dt.Columns.Add("نوع العملية");
            dt.Columns.Add("الموظف");
            dt.Columns.Add("التاريخ");

            var rows = DatabaseHelper.Db.Tables["Returns"]!.AsEnumerable().OrderByDescending(r => Convert.ToInt32(r["Id"]));
            foreach (var r in rows)
                dt.Rows.Add(r["InvoiceNo"], r["ProductName"], r["ReturnedQty"], r["RefundAmount"], r["ReturnType"], r["Cashier"], r["ReturnDate"]);
            dgvLog.DataSource = dt;
        }
    }
}
