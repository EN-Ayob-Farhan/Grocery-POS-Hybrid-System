using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace GrocerySystem
{
    // ==================== 1. شاشة الموردين والمشتريات ====================
    public class SuppliersForm : Form
    {
        private TextBox txtSupName = new TextBox();
        private TextBox txtSupPhone = new TextBox();
        private TextBox txtSupCompany = new TextBox();
        private ComboBox cmbSupplier = new ComboBox();
        private ComboBox cmbProduct = new ComboBox();
        private TextBox txtBuyQty = new TextBox();
        private TextBox txtUnitCost = new TextBox();
        private DataGridView dgvPurchases = new DataGridView();

        public SuppliersForm()
        {
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 85));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            FlowLayoutPanel supBar = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 18, 10, 8), Margin = new Padding(0, 0, 0, 8) };
            txtSupName.Width = 170; txtSupPhone.Width = 130; txtSupCompany.Width = 170;
            Button btnAddSup = UiTheme.MakeButton("➕ إضافة مورد جديد", UiTheme.Primary, 170, 36);
            btnAddSup.Click += BtnAddSup_Click;
            supBar.Controls.AddRange(new Control[] { Lbl("اسم المورد:"), txtSupName, Lbl("الهاتف:"), txtSupPhone, Lbl("الشركة:"), txtSupCompany, btnAddSup });

            FlowLayoutPanel buyBar = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 20, 10, 8), Margin = new Padding(0, 0, 0, 8) };
            cmbSupplier = new ComboBox { Width = 170, DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id" };
            cmbProduct = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id" };
            txtBuyQty.Width = 75; txtBuyQty.Text = "10";
            txtUnitCost.Width = 90;
            Button btnBuy = UiTheme.MakeButton("📥 تسجيل شراء وتوريد للمخزون", UiTheme.Success, 235, 36);
            btnBuy.Click += BtnBuy_Click;
            buyBar.Controls.AddRange(new Control[] { Lbl("المورد:"), cmbSupplier, Lbl("الصنف:"), cmbProduct, Lbl("الكمية:"), txtBuyQty, Lbl("تكلفة الوحدة:"), txtUnitCost, btnBuy });

            dgvPurchases.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvPurchases);

            root.Controls.Add(supBar, 0, 0);
            root.Controls.Add(buyBar, 0, 1);
            root.Controls.Add(dgvPurchases, 0, 2);
            this.Controls.Add(root);

            LoadData();
        }

        private Label Lbl(string t) => new Label { Text = t, AutoSize = true, Font = UiTheme.BoldFont, Padding = new Padding(6, 7, 2, 0) };

        private void LoadData()
        {
            DataTable st = new DataTable(); st.Columns.Add("Id", typeof(int)); st.Columns.Add("Name");
            foreach (DataRow r in DatabaseHelper.Db.Tables["Suppliers"]!.Rows) st.Rows.Add(r["Id"], r["Name"]);
            cmbSupplier.DataSource = st;

            DataTable pt = new DataTable(); pt.Columns.Add("Id", typeof(int)); pt.Columns.Add("Name");
            foreach (DataRow r in DatabaseHelper.Db.Tables["Products"]!.Rows) pt.Rows.Add(r["Id"], r["Name"]);
            cmbProduct.DataSource = pt;

            DataTable hist = new DataTable();
            hist.Columns.Add("الرقم", typeof(int));
            hist.Columns.Add("المورد");
            hist.Columns.Add("الصنف");
            hist.Columns.Add("الكمية الموردة", typeof(int));
            hist.Columns.Add("تكلفة الوحدة", typeof(double));
            hist.Columns.Add("إجمالي الفاتورة", typeof(double));
            hist.Columns.Add("التاريخ");

            var rows = DatabaseHelper.Db.Tables["Purchases"]!.AsEnumerable().OrderByDescending(r => Convert.ToInt32(r["Id"]));
            foreach (var r in rows)
                hist.Rows.Add(r["Id"], r["SupplierName"], r["ProductName"], r["Quantity"], r["UnitCost"], r["TotalCost"], r["PurchaseDate"]);
            dgvPurchases.DataSource = hist;
        }

        private void BtnAddSup_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSupName.Text)) { MessageBox.Show("أدخل اسم المورد."); return; }
            DatabaseHelper.Db.Tables["Suppliers"]!.Rows.Add(null, txtSupName.Text.Trim(), txtSupPhone.Text.Trim(), txtSupCompany.Text.Trim());
            DatabaseHelper.Save();
            txtSupName.Clear(); txtSupPhone.Clear(); txtSupCompany.Clear();
            LoadData();
            MessageBox.Show("تم إضافة المورد بنجاح!");
        }

        private void BtnBuy_Click(object? sender, EventArgs e)
        {
            if (cmbSupplier.SelectedValue == null || cmbSupplier.SelectedValue is DataRowView ||
                cmbProduct.SelectedValue == null || cmbProduct.SelectedValue is DataRowView ||
                !int.TryParse(txtBuyQty.Text, out int qty) || qty <= 0 ||
                !double.TryParse(txtUnitCost.Text, out double cost) || cost < 0)
            {
                MessageBox.Show("تأكد من اختيار المورد والصنف وإدخال كمية وتكلفة صحيحة.", "تنبيه");
                return;
            }

            int supId = Convert.ToInt32(cmbSupplier.SelectedValue);
            int prodId = Convert.ToInt32(cmbProduct.SelectedValue);
            var prod = DatabaseHelper.Db.Tables["Products"]!.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["Id"]) == prodId);
            if (prod == null) return;

            prod["Quantity"] = Convert.ToInt32(prod["Quantity"]) + qty;
            prod["CostPrice"] = cost;

            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            DatabaseHelper.Db.Tables["Purchases"]!.Rows.Add(null, supId, cmbSupplier.Text, prodId, cmbProduct.Text, qty, cost, qty * cost, now);
            DatabaseHelper.Save();
            txtUnitCost.Clear();
            LoadData();
            MessageBox.Show("تم تسجيل فاتورة التوريد وإضافة الكمية للمخزون تلقائياً!", "نجاح");
        }
    }

    // ==================== 2. شاشة التقارير المتقدمة والجرد والتصدير ====================
    public class ReportsForm : Form
    {
        private ComboBox cmbPeriod = new ComboBox();
        private Label lblTotalSales = new Label();
        private Label lblTotalCost = new Label();
        private Label lblNetProfit = new Label();
        private Label lblCash = new Label();
        private Label lblDigital = new Label();
        private Label lblCredit = new Label();
        private DataGridView dgvSales = new DataGridView();

        // تبويب الأصناف الأكثر مبيعاً
        private DataGridView dgvTopProducts = new DataGridView();

        // تبويب الجرد المالي للمخزون
        private Label lblInvCostValue = new Label();
        private Label lblInvRetailValue = new Label();
        private Label lblInvExpectedProfit = new Label();
        private Label lblInvTotalUnits = new Label();
        private DataGridView dgvValuation = new DataGridView();

        public ReportsForm()
        {
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            TabControl tabs = new TabControl { Dock = DockStyle.Fill };

            // ---------- تبويب 1: المبيعات والأرباح وإغلاق الوردية ----------
            TabPage tabSales = new TabPage("📈 المبيعات وإغلاق الوردية (Z-Report)") { BackColor = UiTheme.BgLight, Padding = new Padding(8) };
            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 115));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            FlowLayoutPanel topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 10, 10, 6) };
            cmbPeriod = new ComboBox { Width = 210, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbPeriod.Items.AddRange(new object[] { "تقرير اليوم (الوردية الحالية)", "تقرير هذا الشهر", "التقرير الشامل (الكل)" });
            cmbPeriod.SelectedIndex = 0;
            cmbPeriod.SelectedIndexChanged += (s, e) => RefreshAllReports();

            Button btnPrintZ = UiTheme.MakeButton("🖨️ طباعة تقرير الوردية (Z-Report)", UiTheme.Purple, 255, 36);
            btnPrintZ.Click += BtnPrintZ_Click;

            Button btnExportSales = UiTheme.MakeButton("📊 تصدير Excel", UiTheme.Success, 145, 36);
            btnExportSales.Click += (s, e) => CsvExporter.ExportGrid(dgvSales, "SalesReport");

            topBar.Controls.AddRange(new Control[]
            {
                new Label { Text = "الفترة:", AutoSize = true, Font = UiTheme.BoldFont, Padding = new Padding(8, 7, 0, 0) },
                cmbPeriod, btnPrintZ, btnExportSales
            });

            TableLayoutPanel kpis = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 1 };
            for (int i = 0; i < 6; i++) kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16.66f));

            kpis.Controls.Add(Card("💰 إجمالي المبيعات", lblTotalSales, UiTheme.Primary), 0, 0);
            kpis.Controls.Add(Card("📦 تكلفة البضاعة", lblTotalCost, Color.SlateGray), 1, 0);
            kpis.Controls.Add(Card("📈 صافي الربح", lblNetProfit, UiTheme.Success), 2, 0);
            kpis.Controls.Add(Card("💵 مبيعات الكاش", lblCash, Color.Teal), 3, 0);
            kpis.Controls.Add(Card("💳 إلكتروني/محفظة", lblDigital, UiTheme.Purple), 4, 0);
            kpis.Controls.Add(Card("🧾 مبيعات الآجل", lblCredit, UiTheme.Warning), 5, 0);

            dgvSales.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvSales);

            root.Controls.Add(topBar, 0, 0);
            root.Controls.Add(kpis, 0, 1);
            root.Controls.Add(dgvSales, 0, 2);
            tabSales.Controls.Add(root);

            // ---------- تبويب 2: الأصناف الأكثر مبيعاً وربحية ----------
            TabPage tabTop = new TabPage("🏆 الأصناف الأكثر مبيعاً وربحية") { BackColor = UiTheme.BgLight, Padding = new Padding(8) };
            FlowLayoutPanel topProdBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 10, 10, 6) };
            Label lblTopHint = new Label { Text = "ترتيب الأصناف حسب أعلى كمية مبيعات وإيرادات (مرتبط بالفترة المختارة في التبويب الأول):", AutoSize = true, Font = UiTheme.BoldFont, ForeColor = UiTheme.DarkNav, Padding = new Padding(6, 7, 0, 0) };
            Button btnExportTop = UiTheme.MakeButton("📊 تصدير Excel", UiTheme.Success, 145, 34);
            btnExportTop.Click += (s, e) => CsvExporter.ExportGrid(dgvTopProducts, "TopSellingProducts");
            topProdBar.Controls.AddRange(new Control[] { lblTopHint, btnExportTop });

            dgvTopProducts.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvTopProducts);
            tabTop.Controls.Add(dgvTopProducts);
            tabTop.Controls.Add(topProdBar);

            // ---------- تبويب 3: الجرد المالي وتقييم المخزون ----------
            TabPage tabVal = new TabPage("📦 الجرد المالي وتقييم المخزون") { BackColor = UiTheme.BgLight, Padding = new Padding(8) };
            TableLayoutPanel valRoot = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            valRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            valRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 115));
            valRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            FlowLayoutPanel valBar = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 10, 10, 6) };
            Button btnRefreshVal = UiTheme.MakeButton("🔄 تحديث الجرد", UiTheme.Primary, 145, 36);
            btnRefreshVal.Click += (s, e) => RefreshInventoryValuation();
            Button btnPrintVal = UiTheme.MakeButton("🖨️ طباعة ملخص الجرد المالي", UiTheme.Purple, 225, 36);
            btnPrintVal.Click += BtnPrintValuation_Click;
            Button btnExportVal = UiTheme.MakeButton("📊 تصدير الجرد Excel", UiTheme.Success, 175, 36);
            btnExportVal.Click += (s, e) => CsvExporter.ExportGrid(dgvValuation, "InventoryValuation");
            valBar.Controls.AddRange(new Control[] { btnRefreshVal, btnPrintVal, btnExportVal });

            TableLayoutPanel valKpis = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
            for (int i = 0; i < 4; i++) valKpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            valKpis.Controls.Add(Card("💰 رأس المال بالمخزون (التكلفة)", lblInvCostValue, UiTheme.Primary), 0, 0);
            valKpis.Controls.Add(Card("🏷️ القيمة البيعية المتوقعة", lblInvRetailValue, Color.Teal), 1, 0);
            valKpis.Controls.Add(Card("📈 صافي الربح المتوقع", lblInvExpectedProfit, UiTheme.Success), 2, 0);
            valKpis.Controls.Add(Card("📦 إجمالي الوحدات بالمخزون", lblInvTotalUnits, UiTheme.Purple), 3, 0);

            dgvValuation.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvValuation);

            valRoot.Controls.Add(valBar, 0, 0);
            valRoot.Controls.Add(valKpis, 0, 1);
            valRoot.Controls.Add(dgvValuation, 0, 2);
            tabVal.Controls.Add(valRoot);

            tabs.TabPages.AddRange(new TabPage[] { tabSales, tabTop, tabVal });
            this.Controls.Add(tabs);

            RefreshAllReports();
        }

        private Panel Card(string title, Label valLbl, Color accent)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(4) };
            Panel bar = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = accent };
            Label l = new Label { Text = title, Dock = DockStyle.Top, Height = 30, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.DimGray, TextAlign = ContentAlignment.BottomCenter };
            valLbl.Dock = DockStyle.Fill;
            valLbl.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            valLbl.ForeColor = accent;
            valLbl.TextAlign = ContentAlignment.MiddleCenter;
            p.Controls.Add(valLbl);
            p.Controls.Add(l);
            p.Controls.Add(bar);
            return p;
        }

        private string GetDatePrefix()
        {
            if (cmbPeriod.SelectedIndex == 0) return DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (cmbPeriod.SelectedIndex == 1) return DateTime.Today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            return "";
        }

        private void RefreshAllReports()
        {
            RefreshSalesAndTopProducts();
            RefreshInventoryValuation();
        }

        private void RefreshSalesAndTopProducts()
        {
            string prefix = GetDatePrefix();
            string curr = DatabaseHelper.GetSetting("Currency", "ريال");
            double sales = 0, cost = 0, profit = 0, cash = 0, digital = 0, credit = 0;

            var validSaleIds = new HashSet<int>();

            DataTable dt = new DataTable();
            dt.Columns.Add("رقم الفاتورة");
            dt.Columns.Add("الكاشير");
            dt.Columns.Add("العميل");
            dt.Columns.Add("طريقة الدفع");
            dt.Columns.Add("الإجمالي", typeof(double));
            dt.Columns.Add("صافي الربح", typeof(double));
            dt.Columns.Add("التاريخ والوقت");

            var rows = DatabaseHelper.Db.Tables["Sales"]!.AsEnumerable().OrderByDescending(r => Convert.ToInt32(r["Id"]));
            foreach (var r in rows)
            {
                string d = r["SaleDate"]?.ToString() ?? "";
                if (!string.IsNullOrEmpty(prefix) && !d.StartsWith(prefix)) continue;

                validSaleIds.Add(Convert.ToInt32(r["Id"]));
                double tot = Convert.ToDouble(r["Total"]);
                double c = Convert.ToDouble(r["TotalCost"]);
                double p = Convert.ToDouble(r["Profit"]);
                string pm = r["PaymentMethod"]?.ToString() ?? "";

                sales += tot; cost += c; profit += p;
                if (pm.Contains("كاش")) cash += tot;
                else if (pm.Contains("آجل")) credit += tot;
                else digital += tot;

                dt.Rows.Add(r["InvoiceNo"], r["Cashier"], r["CustomerName"], pm, tot, p, d);
            }

            lblTotalSales.Text = $"{sales:N0} {curr}";
            lblTotalCost.Text = $"{cost:N0} {curr}";
            lblNetProfit.Text = $"{profit:N0} {curr}";
            lblCash.Text = $"{cash:N0} {curr}";
            lblDigital.Text = $"{digital:N0} {curr}";
            lblCredit.Text = $"{credit:N0} {curr}";
            dgvSales.DataSource = dt;

            // حساب الأصناف الأكثر مبيعاً وربحية
            var itemsTbl = DatabaseHelper.Db.Tables["SaleItems"]!;
            var grouped = itemsTbl.AsEnumerable()
                .Where(r => validSaleIds.Contains(Convert.ToInt32(r["SaleId"])) && Convert.ToInt32(r["Quantity"]) > 0)
                .GroupBy(r => new
                {
                    ProductId = Convert.ToInt32(r["ProductId"]),
                    ProductName = r["ProductName"]?.ToString() ?? "",
                    Unit = r["Unit"]?.ToString() ?? ""
                })
                .Select(g => new
                {
                    g.Key.ProductName,
                    g.Key.Unit,
                    TotalQty = g.Sum(x => Convert.ToInt32(x["Quantity"])),
                    TotalRevenue = g.Sum(x => Convert.ToDouble(x["LineTotal"])),
                    TotalCost = g.Sum(x => Convert.ToDouble(x["CostPrice"]) * Convert.ToInt32(x["Quantity"]))
                })
                .OrderByDescending(x => x.TotalQty)
                .ThenByDescending(x => x.TotalRevenue)
                .ToList();

            DataTable topDt = new DataTable();
            topDt.Columns.Add("الترتيب", typeof(int));
            topDt.Columns.Add("اسم الصنف");
            topDt.Columns.Add("الوحدة");
            topDt.Columns.Add("الكمية المباعة", typeof(int));
            topDt.Columns.Add($"إجمالي المبيعات ({curr})", typeof(double));
            topDt.Columns.Add($"إجمالي التكلفة ({curr})", typeof(double));
            topDt.Columns.Add($"صافي الربح ({curr})", typeof(double));

            int rank = 1;
            foreach (var item in grouped)
            {
                topDt.Rows.Add(rank++, item.ProductName, item.Unit, item.TotalQty, item.TotalRevenue, item.TotalCost, item.TotalRevenue - item.TotalCost);
            }
            dgvTopProducts.DataSource = topDt;
        }

        private void RefreshInventoryValuation()
        {
            string curr = DatabaseHelper.GetSetting("Currency", "ريال");
            var prods = DatabaseHelper.Db.Tables["Products"]!;

            double totalCostVal = 0, totalRetailVal = 0;
            int totalUnits = 0;

            DataTable dt = new DataTable();
            dt.Columns.Add("الباركود");
            dt.Columns.Add("اسم الصنف");
            dt.Columns.Add("التصنيف");
            dt.Columns.Add("الوحدة");
            dt.Columns.Add("الكمية", typeof(int));
            dt.Columns.Add("تكلفة الوحدة", typeof(double));
            dt.Columns.Add("سعر البيع", typeof(double));
            dt.Columns.Add("إجمالي التكلفة", typeof(double));
            dt.Columns.Add("إجمالي البيع المتوقع", typeof(double));
            dt.Columns.Add("الربح المتوقع", typeof(double));

            foreach (DataRow r in prods.Rows)
            {
                int qty = Convert.ToInt32(r["Quantity"]);
                double cost = Convert.ToDouble(r["CostPrice"]);
                double price = Convert.ToDouble(r["Price"]);
                double lineCost = qty * cost;
                double lineRetail = qty * price;

                totalUnits += qty;
                totalCostVal += lineCost;
                totalRetailVal += lineRetail;

                dt.Rows.Add(r["Barcode"], r["Name"], r["Category"], r["Unit"], qty, cost, price, lineCost, lineRetail, lineRetail - lineCost);
            }

            lblInvCostValue.Text = $"{totalCostVal:N0} {curr}";
            lblInvRetailValue.Text = $"{totalRetailVal:N0} {curr}";
            lblInvExpectedProfit.Text = $"{(totalRetailVal - totalCostVal):N0} {curr}";
            lblInvTotalUnits.Text = $"{totalUnits:N0} وحدة";
            dgvValuation.DataSource = dt;
        }

        private void BtnPrintZ_Click(object? sender, EventArgs e)
        {
            string store = AppConfig.StoreName;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("========== تقرير إغلاق الوردية (Z-Report) ==========");
            sb.AppendLine($"المتجر: {store}");
            sb.AppendLine($"الفترة: {cmbPeriod.Text}");
            sb.AppendLine($"تاريخ الطباعة: {DateTime.Now:yyyy-MM-dd HH:mm}   |   المستخدم: {DatabaseHelper.CurrentUser.FullName}");
            sb.AppendLine("--------------------------------------------------");
            sb.AppendLine($"إجمالي المبيعات: {lblTotalSales.Text}");
            sb.AppendLine($"تكلفة البضاعة المباعة: {lblTotalCost.Text}");
            sb.AppendLine($"صافي الأرباح: {lblNetProfit.Text}");
            sb.AppendLine("--------------------------------------------------");
            sb.AppendLine("تفصيل الصندوق:");
            sb.AppendLine($"- مبيعات الكاش (النقدي): {lblCash.Text}");
            sb.AppendLine($"- بطاقة / محفظة إلكترونية: {lblDigital.Text}");
            sb.AppendLine($"- مبيعات الآجل (الديون): {lblCredit.Text}");
            sb.AppendLine($"عدد الفواتير: {dgvSales.Rows.Count}");
            sb.AppendLine("==================================================");

            DatabaseHelper.PrintTextDocument("تقرير إغلاق الوردية", sb.ToString());
        }

        private void BtnPrintValuation_Click(object? sender, EventArgs e)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("========== تقرير الجرد المالي وتقييم المخزون ==========");
            sb.AppendLine($"المتجر: {AppConfig.StoreName}");
            sb.AppendLine($"تاريخ الجرد: {DateTime.Now:yyyy-MM-dd HH:mm}   |   المستخدم: {DatabaseHelper.CurrentUser.FullName}");
            sb.AppendLine("--------------------------------------------------");
            sb.AppendLine($"عدد الأصناف المسجلة: {dgvValuation.Rows.Count}");
            sb.AppendLine($"إجمالي الوحدات بالمخزون: {lblInvTotalUnits.Text}");
            sb.AppendLine($"رأس المال (بسعر التكلفة): {lblInvCostValue.Text}");
            sb.AppendLine($"القيمة البيعية المتوقعة: {lblInvRetailValue.Text}");
            sb.AppendLine($"صافي الربح المتوقع من المخزون: {lblInvExpectedProfit.Text}");
            sb.AppendLine("==================================================");

            DatabaseHelper.PrintTextDocument("تقرير الجرد المالي", sb.ToString());
        }
    }

    // ==================== 3. شاشة الإعدادات والمستخدمين والتراخيص ====================
    public class SettingsForm : Form
    {
        private TextBox txtStoreName = new TextBox();
        private TextBox txtStorePhone = new TextBox();
        private TextBox txtStoreAddr = new TextBox();
        private TextBox txtCurrency = new TextBox();
        private TextBox txtReceiptFooter = new TextBox();

        private TextBox txtNewUser = new TextBox();
        private TextBox txtNewPass = new TextBox();
        private TextBox txtNewFull = new TextBox();
        private ComboBox cmbRole = new ComboBox();
        private DataGridView dgvUsers = new DataGridView();

        private Label lblDbInfo = new Label();
        private Label lblLicSummary = new Label();

        public SettingsForm()
        {
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            TabControl tabs = new TabControl { Dock = DockStyle.Fill };

            // تبويب 1: إعدادات وتخصيص المتجر (White-Label)
            TabPage tabStore = new TabPage("🏪 تخصيص المتجر والفواتير") { BackColor = Color.White, Padding = new Padding(25) };
            TableLayoutPanel sg = new TableLayoutPanel { Width = 620, Height = 300, ColumnCount = 2, RowCount = 6, Left = 40, Top = 20 };
            sg.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
            sg.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            for (int i = 0; i < 6; i++) sg.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

            txtStoreName = new TextBox { Dock = DockStyle.Fill, Text = AppConfig.StoreName };
            txtStorePhone = new TextBox { Dock = DockStyle.Fill, Text = DatabaseHelper.GetSetting("StorePhone") };
            txtStoreAddr = new TextBox { Dock = DockStyle.Fill, Text = DatabaseHelper.GetSetting("StoreAddress") };
            txtCurrency = new TextBox { Dock = DockStyle.Fill, Text = DatabaseHelper.GetSetting("Currency", "ريال") };
            txtReceiptFooter = new TextBox { Dock = DockStyle.Fill, Text = AppConfig.ReceiptFooter };

            Button btnSaveStore = UiTheme.MakeButton("💾 حفظ إعدادات المتجر", UiTheme.Success, 220, 38);
            btnSaveStore.Click += (s, e) =>
            {
                DatabaseHelper.SetSetting("StoreName", txtStoreName.Text.Trim(), false);
                DatabaseHelper.SetSetting("StorePhone", txtStorePhone.Text.Trim(), false);
                DatabaseHelper.SetSetting("StoreAddress", txtStoreAddr.Text.Trim(), false);
                DatabaseHelper.SetSetting("Currency", txtCurrency.Text.Trim(), false);
                DatabaseHelper.SetSetting("ReceiptFooter", txtReceiptFooter.Text.Trim(), true);
                MessageBox.Show("تم حفظ إعدادات وتخصيص المتجر بنجاح!", "نجاح");
            };

            sg.Controls.Add(txtStoreName, 0, 0); sg.Controls.Add(RLbl("اسم البقالة / السوبرماركت:"), 1, 0);
            sg.Controls.Add(txtStorePhone, 0, 1); sg.Controls.Add(RLbl("رقم الهاتف (للفواتير):"), 1, 1);
            sg.Controls.Add(txtStoreAddr, 0, 2); sg.Controls.Add(RLbl("العنوان:"), 1, 2);
            sg.Controls.Add(txtCurrency, 0, 3); sg.Controls.Add(RLbl("العملة:"), 1, 3);
            sg.Controls.Add(txtReceiptFooter, 0, 4); sg.Controls.Add(RLbl("عبارة أسفل الفاتورة:"), 1, 4);
            sg.Controls.Add(btnSaveStore, 0, 5);
            tabStore.Controls.Add(sg);

            // تبويب 2: إدارة المستخدمين
            TabPage tabUsers = new TabPage("🔑 إدارة المستخدمين والصلاحيات") { BackColor = UiTheme.BgLight, Padding = new Padding(12) };
            FlowLayoutPanel uBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 14, 10, 8) };
            txtNewFull.Width = 140; txtNewUser.Width = 110; txtNewPass.Width = 100;
            cmbRole = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbRole.Items.AddRange(new object[] { "كاشير", "مدير النظام" });
            cmbRole.SelectedIndex = 0;

            Button btnAddU = UiTheme.MakeButton("➕ إضافة مستخدم", UiTheme.Success, 145, 34);
            btnAddU.Click += BtnAddU_Click;
            Button btnDelU = UiTheme.MakeButton("🗑️ حذف محدد", UiTheme.Danger, 125, 34);
            btnDelU.Click += BtnDelU_Click;

            uBar.Controls.AddRange(new Control[]
            {
                RLbl("الاسم الكامل:"), txtNewFull, RLbl("اسم الدخول:"), txtNewUser,
                RLbl("كلمة المرور:"), txtNewPass, RLbl("الصلاحية:"), cmbRole, btnAddU, btnDelU
            });

            dgvUsers.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvUsers);
            tabUsers.Controls.Add(dgvUsers);
            tabUsers.Controls.Add(uBar);
            LoadUsers();

            // تبويب 3: السيرفر وقاعدة البيانات والنسخ الاحتياطي
            TabPage tabDb = new TabPage("🗄️ السيرفر والنسخ الاحتياطي") { BackColor = Color.White, Padding = new Padding(25) };
            FlowLayoutPanel dbFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };

            lblDbInfo = new Label
            {
                AutoSize = true,
                Font = UiTheme.BoldFont,
                ForeColor = UiTheme.DarkNav,
                Margin = new Padding(0, 0, 0, 18)
            };
            RefreshDbInfo();

            Button btnServerSwitch = UiTheme.MakeButton("⚙️ تبديل السيرفر (أوفلاين / أونلاين)", UiTheme.DarkNav, 310, 44);
            btnServerSwitch.Margin = new Padding(0, 0, 0, 12);
            btnServerSwitch.Click += (s, e) =>
            {
                using var frm = new ServerConfigForm();
                if (frm.ShowDialog() == DialogResult.OK)
                {
                    DatabaseHelper.ReconnectFromConfig();
                    RefreshDbInfo();
                    LoadUsers();
                    MessageBox.Show("تم تحديث الاتصال بالسيرفر بنجاح!", "نجاح");
                }
            };

            Button btnOpenFolder = UiTheme.MakeButton("📂 فتح مجلد ملفات النظام والترخيص", UiTheme.Primary, 310, 44);
            btnOpenFolder.Margin = new Padding(0, 0, 0, 12);
            btnOpenFolder.Click += (s, e) => DatabaseHelper.OpenDataFolder();

            Button btnBackup = UiTheme.MakeButton("💾 أخذ نسخة احتياطية (Backup XML)", UiTheme.Success, 310, 44);
            btnBackup.Margin = new Padding(0, 0, 0, 12);
            btnBackup.Click += (s, e) =>
            {
                using SaveFileDialog sfd = new SaveFileDialog { Filter = "Grocery DB Backup|*.xml", FileName = $"GroceryBackup_{DateTime.Now:yyyyMMdd_HHmm}.xml" };
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    DatabaseHelper.BackupDatabase(sfd.FileName);
                    MessageBox.Show("تم حفظ النسخة الاحتياطية بنجاح!", "نجاح");
                }
            };

            Button btnRestore = UiTheme.MakeButton("♻️ استعادة نسخة احتياطية (Restore)", UiTheme.Warning, 310, 44);
            btnRestore.Margin = new Padding(0, 0, 0, 12);
            btnRestore.Click += (s, e) =>
            {
                using OpenFileDialog ofd = new OpenFileDialog { Filter = "Grocery DB Backup|*.xml" };
                if (ofd.ShowDialog() == DialogResult.OK && MessageBox.Show("هل تريد الاستمرار؟", "تأكيد", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    DatabaseHelper.RestoreDatabase(ofd.FileName);
                }
            };

            Button btnSeed = UiTheme.MakeButton("✨ تحميل بيانات تجريبية جاهزة", UiTheme.Purple, 310, 44);
            btnSeed.Click += (s, e) =>
            {
                DatabaseHelper.SeedDemoData();
                MessageBox.Show("تمت إضافة البيانات التجريبية بنجاح!", "نجاح");
            };

            dbFlow.Controls.AddRange(new Control[] { lblDbInfo, btnServerSwitch, btnOpenFolder, btnBackup, btnRestore, btnSeed });
            tabDb.Controls.Add(dbFlow);

            // تبويب 4: الترخيص والتأجير
            TabPage tabLic = new TabPage("🔐 الترخيص والتأجير") { BackColor = Color.White, Padding = new Padding(25) };
            FlowLayoutPanel licFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };

            lblLicSummary = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = UiTheme.DarkNav,
                Margin = new Padding(0, 0, 0, 20)
            };
            RefreshLicenseInfo();

            Button btnOpenLic = UiTheme.MakeButton("🔑 تفعيل / تجديد الاشتراك (ومولّد المفاتيح)", UiTheme.Purple, 340, 46);
            btnOpenLic.Click += (s, e) =>
            {
                using var frm = new LicenseForm(false);
                frm.ShowDialog();
                RefreshLicenseInfo();
                txtStoreName.Text = AppConfig.StoreName;
            };

            licFlow.Controls.AddRange(new Control[] { lblLicSummary, btnOpenLic });
            tabLic.Controls.Add(licFlow);

            tabs.TabPages.AddRange(new TabPage[] { tabStore, tabUsers, tabDb, tabLic });
            this.Controls.Add(tabs);
        }

        private void RefreshDbInfo()
        {
            lblDbInfo.Text = $"حالة الاتصال الحالية: {AppConfig.CurrentModeBadge}\nالسيرفر: {AppConfig.Current.ServerName}   |   قاعدة البيانات: {AppConfig.Current.DatabaseName}";
        }

        private void RefreshLicenseInfo()
        {
            var lic = LicenseManager.LoadCurrentLicense();
            string expText = lic.IsLifetime ? "مدى الحياة (دائم)" : $"{lic.ExpiresAt:yyyy-MM-dd} (متبقي {lic.DaysRemaining} يوم)";
            lblLicSummary.Text =
                $"حالة الترخيص: {lic.StatusSummary}\n\n" +
                $"المرخّص له (المتجر): {lic.CustomerStore}\n" +
                $"نوع الباقة: {lic.PlanName}\n" +
                $"تاريخ الانتهاء: {expText}\n" +
                $"كود الجهاز (Machine ID): {LicenseManager.GetMachineId()}";
        }

        private Label RLbl(string t) => new Label { Text = t, AutoSize = true, Font = UiTheme.BoldFont, Padding = new Padding(6, 7, 2, 0), TextAlign = ContentAlignment.MiddleRight };

        private void LoadUsers()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("الرقم", typeof(int));
            dt.Columns.Add("الاسم الكامل");
            dt.Columns.Add("اسم الدخول");
            dt.Columns.Add("الصلاحية");
            foreach (DataRow r in DatabaseHelper.Db.Tables["Users"]!.Rows)
                dt.Rows.Add(r["Id"], r["FullName"], r["Username"], r["Role"]);
            dgvUsers.DataSource = dt;
        }

        private void BtnAddU_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNewUser.Text) || string.IsNullOrWhiteSpace(txtNewPass.Text) || string.IsNullOrWhiteSpace(txtNewFull.Text))
            {
                MessageBox.Show("املأ جميع حقول المستخدم الجديد.");
                return;
            }
            var t = DatabaseHelper.Db.Tables["Users"]!;
            if (t.AsEnumerable().Any(r => string.Equals(r["Username"]?.ToString(), txtNewUser.Text.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show("اسم الدخول مستخدم مسبقاً!");
                return;
            }
            t.Rows.Add(null, txtNewUser.Text.Trim(), txtNewPass.Text.Trim(), txtNewFull.Text.Trim(), cmbRole.Text);
            DatabaseHelper.Save();
            txtNewFull.Clear(); txtNewUser.Clear(); txtNewPass.Clear();
            LoadUsers();
            MessageBox.Show("تم إضافة المستخدم بنجاح!");
        }

        private void BtnDelU_Click(object? sender, EventArgs e)
        {
            if (dgvUsers.SelectedRows.Count == 0) return;
            int id = Convert.ToInt32(dgvUsers.SelectedRows[0].Cells["الرقم"].Value);
            if (id == DatabaseHelper.CurrentUser.Id)
            {
                MessageBox.Show("لا يمكنك حذف حسابك الذي تستخدمه حالياً!");
                return;
            }
            var t = DatabaseHelper.Db.Tables["Users"]!;
            var r = t.AsEnumerable().FirstOrDefault(x => Convert.ToInt32(x["Id"]) == id);
            if (r != null) r.Delete();
            DatabaseHelper.Save();
            LoadUsers();
        }
    }
}