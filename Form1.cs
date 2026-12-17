using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace GrocerySystem
{
    public partial class Form1 : Form
    {
        public bool LoggedOut { get; private set; } = false;

        private Panel pnlSidebar = new Panel();
        private Panel pnlTop = new Panel();
        private Panel pnlContent = new Panel();
        private Label lblPageTitle = new Label();
        private Label lblStoreHeader = new Label();
        private Label lblUserClock = new Label();
        private System.Windows.Forms.Timer clockTimer = new System.Windows.Forms.Timer();

        // عناصر شاشة المخزون
        private DataGridView dgvProducts = new DataGridView();
        private TextBox txtBarcode = new TextBox();
        private TextBox txtName = new TextBox();
        private ComboBox cmbCategory = new ComboBox();
        private ComboBox cmbUnit = new ComboBox();
        private TextBox txtCost = new TextBox();
        private TextBox txtPrice = new TextBox();
        private TextBox txtQty = new TextBox();
        private TextBox txtMinStock = new TextBox();
        private DateTimePicker dtpExpiry = new DateTimePicker();
        private TextBox txtSearchProd = new TextBox();
        private ComboBox cmbFilterProd = new ComboBox();
        private int? selectedProductId = null;

        public Form1()
        {
            this.Text = $"{AppConfig.StoreName} - {AppConfig.ProductName} {AppConfig.ProductVersion}";
            this.WindowState = FormWindowState.Maximized;
            this.MinimumSize = new Size(1100, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            BuildShell();
            ShowDashboard();

            clockTimer.Interval = 1000;
            clockTimer.Tick += (s, e) => UpdateTopClock();
            clockTimer.Start();
            UpdateTopClock();
        }

        private void UpdateTopClock()
        {
            lblStoreHeader.Text = "🏪 " + AppConfig.StoreName;
            lblUserClock.Text = $"{AppConfig.CurrentModeBadge}  |  👤 {DatabaseHelper.CurrentUser.FullName} ({DatabaseHelper.CurrentUser.Role})  |  🕒 {DateTime.Now:yyyy-MM-dd hh:mm:ss tt}";
        }

        private void BuildShell()
        {
            // الشريط العلوي
            pnlTop.Dock = DockStyle.Top;
            pnlTop.Height = 58;
            pnlTop.BackColor = Color.White;
            pnlTop.Padding = new Padding(15, 0, 15, 0);

            lblPageTitle.Font = UiTheme.TitleFont;
            lblPageTitle.ForeColor = UiTheme.TextDark;
            lblPageTitle.Dock = DockStyle.Right;
            lblPageTitle.Width = 350;
            lblPageTitle.TextAlign = ContentAlignment.MiddleRight;

            lblUserClock.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblUserClock.ForeColor = Color.DimGray;
            lblUserClock.Dock = DockStyle.Left;
            lblUserClock.Width = 740;
            lblUserClock.TextAlign = ContentAlignment.MiddleLeft;

            pnlTop.Controls.Add(lblPageTitle);
            pnlTop.Controls.Add(lblUserClock);

            // القائمة الجانبية اليمنى
            pnlSidebar.Dock = DockStyle.Right;
            pnlSidebar.Width = 260;
            pnlSidebar.BackColor = UiTheme.DarkNav;

            lblStoreHeader.Dock = DockStyle.Top;
            lblStoreHeader.Height = 68;
            lblStoreHeader.ForeColor = Color.White;
            lblStoreHeader.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
            lblStoreHeader.TextAlign = ContentAlignment.MiddleCenter;
            lblStoreHeader.BackColor = Color.FromArgb(15, 23, 42);

            FlowLayoutPanel navFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(8, 12, 8, 8)
            };

            navFlow.Controls.Add(MakeNavBtn("🏠  لوحة التحكم", () => ShowDashboard()));
            navFlow.Controls.Add(MakeNavBtn("🛒  نقطة البيع (POS)", () => EmbedForm("🛒 نقطة البيع السريعة (POS)", new SellForm()), UiTheme.Success));
            navFlow.Controls.Add(MakeNavBtn("📦  المنتجات والمخزون", () => ShowInventory()));
            navFlow.Controls.Add(MakeNavBtn("👥  العملاء والآجل", () => EmbedForm("👥 إدارة العملاء وحسابات الآجل", new CustomersForm())));
            navFlow.Controls.Add(MakeNavBtn("↩️  المرتجعات والاستبدال", () => EmbedForm("↩️ إدارة المرتجعات والاستبدال", new ReturnsForm())));

            if (DatabaseHelper.CurrentUser.IsAdmin)
            {
                navFlow.Controls.Add(MakeNavBtn("🚚  الموردين والمشتريات", () => EmbedForm("🚚 إدارة الموردين وفواتير الشراء", new SuppliersForm())));
                navFlow.Controls.Add(MakeNavBtn("📊  التقارير والجرد", () => EmbedForm("📊 التقارير المالية والأرباح والجرد", new ReportsForm())));
                navFlow.Controls.Add(MakeNavBtn("🛡️  سجل المراقبة", () => EmbedForm("🛡️ سجل مراقبة العمليات (SQL Trigger)", new AuditLogForm())));
                navFlow.Controls.Add(MakeNavBtn("⚙️  الإعدادات والتراخيص", () => EmbedForm("⚙️ إعدادات النظام والمستخدمين والتراخيص", new SettingsForm())));
            }

            Button btnLogout = MakeNavBtn("🚪  تسجيل الخروج", () =>
            {
                LoggedOut = true;
                clockTimer.Stop();
                this.Close();
            }, UiTheme.Danger);
            btnLogout.Dock = DockStyle.Bottom;
            btnLogout.Height = 46;

            pnlSidebar.Controls.Add(navFlow);
            pnlSidebar.Controls.Add(lblStoreHeader);
            pnlSidebar.Controls.Add(btnLogout);

            // منطقة المحتوى
            pnlContent.Dock = DockStyle.Fill;
            pnlContent.BackColor = UiTheme.BgLight;
            pnlContent.Padding = new Padding(15);

            this.Controls.Add(pnlContent);
            this.Controls.Add(pnlTop);
            this.Controls.Add(pnlSidebar);
        }

        private Button MakeNavBtn(string text, Action onClick, Color? customBg = null)
        {
            Color baseBg = customBg ?? UiTheme.DarkNav;
            Button b = new Button
            {
                Text = text,
                Width = 240,
                Height = 44,
                BackColor = baseBg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = UiTheme.BoldFont,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 12, 0),
                Margin = new Padding(0, 0, 0, 5),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = customBg.HasValue ? ControlPaint.Light(baseBg, 0.1f) : UiTheme.DarkNavHover;
            b.Click += (s, e) => onClick();
            return b;
        }

        private void ClearContent()
        {
            foreach (Control c in pnlContent.Controls) c.Dispose();
            pnlContent.Controls.Clear();
        }

        private void EmbedForm(string title, Form child)
        {
            ClearContent();
            lblPageTitle.Text = title;
            child.TopLevel = false;
            child.FormBorderStyle = FormBorderStyle.None;
            child.Dock = DockStyle.Fill;
            pnlContent.Controls.Add(child);
            child.Show();
        }

        // ==================== لوحة التحكم والتنبيهات ====================
        private void ShowDashboard()
        {
            ClearContent();
            lblPageTitle.Text = "🏠 لوحة التحكم والتنبيهات الذكية";
            string curr = DatabaseHelper.GetSetting("Currency", "ريال");
            string todayPrefix = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            var sales = DatabaseHelper.Db.Tables["Sales"]!;
            var prods = DatabaseHelper.Db.Tables["Products"]!;

            double todaySales = 0, todayProfit = 0;
            foreach (DataRow r in sales.Rows)
            {
                if ((r["SaleDate"]?.ToString() ?? "").StartsWith(todayPrefix))
                {
                    todaySales += Convert.ToDouble(r["Total"]);
                    todayProfit += Convert.ToDouble(r["Profit"]);
                }
            }

            double totalDebts = DatabaseHelper.GetTotalAllDebts();

            DataTable lowStockDt = new DataTable();
            lowStockDt.Columns.Add("الصنف");
            lowStockDt.Columns.Add("الوحدة");
            lowStockDt.Columns.Add("المتوفر");
            lowStockDt.Columns.Add("حد التنبيه");

            DataTable expiryDt = new DataTable();
            expiryDt.Columns.Add("الصنف");
            expiryDt.Columns.Add("تاريخ الانتهاء");
            expiryDt.Columns.Add("الحالة");

            foreach (DataRow p in prods.Rows)
            {
                int q = Convert.ToInt32(p["Quantity"]);
                int min = Convert.ToInt32(p["MinStock"]);
                if (q <= min)
                    lowStockDt.Rows.Add(p["Name"], p["Unit"], q, min);

                string expStr = p["ExpiryDate"]?.ToString() ?? "";
                if (DateTime.TryParseExact(expStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime expDate))
                {
                    int days = (expDate - DateTime.Today).Days;
                    if (days <= 30)
                    {
                        string status = days < 0 ? $"⚠️ منتهي منذ {-days} يوم" : $"⏳ باقي {days} يوم";
                        expiryDt.Rows.Add(p["Name"], expStr, status);
                    }
                }
            }

            TableLayoutPanel mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // بطاقات الإحصائيات
            TableLayoutPanel cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1 };
            for (int i = 0; i < 5; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

            cards.Controls.Add(MakeKpiCard("💰 مبيعات اليوم", $"{todaySales:N0} {curr}", UiTheme.Success), 0, 0);
            string profitVal = DatabaseHelper.CurrentUser.IsAdmin ? $"{todayProfit:N0} {curr}" : "للمدير فقط";
            cards.Controls.Add(MakeKpiCard("📈 صافي ربح اليوم", profitVal, UiTheme.Primary), 1, 0);
            cards.Controls.Add(MakeKpiCard("🧾 إجمالي الديون (الآجل)", $"{totalDebts:N0} {curr}", UiTheme.Warning), 2, 0);
            cards.Controls.Add(MakeKpiCard("📉 نواقص المخزون", $"{lowStockDt.Rows.Count} صنف", UiTheme.Danger), 3, 0);
            cards.Controls.Add(MakeKpiCard("⏰ تنبيهات الصلاحية", $"{expiryDt.Rows.Count} صنف", UiTheme.Purple), 4, 0);

            // أزرار الوصول السريع
            FlowLayoutPanel quickBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = true,
                Padding = new Padding(0, 8, 0, 0)
            };
            Button bPos = UiTheme.MakeButton("🛒 فتح الكاشير", UiTheme.Success, 165, 42);
            bPos.Click += (s, e) => EmbedForm("🛒 نقطة البيع السريعة (POS)", new SellForm());
            quickBar.Controls.Add(bPos);

            Button bInv = UiTheme.MakeButton("➕ إضافة بضاعة", UiTheme.Primary, 165, 42);
            bInv.Click += (s, e) => ShowInventory();
            quickBar.Controls.Add(bInv);

            Button bReturns = UiTheme.MakeButton("↩️ المرتجعات", UiTheme.Warning, 155, 42);
            bReturns.Click += (s, e) => EmbedForm("↩️ إدارة المرتجعات والاستبدال", new ReturnsForm());
            quickBar.Controls.Add(bReturns);

            Button bCustomers = UiTheme.MakeButton("👥 إدارة العملاء", UiTheme.Purple, 165, 42);
            bCustomers.Click += (s, e) => EmbedForm("👥 إدارة العملاء وحسابات الآجل", new CustomersForm());
            quickBar.Controls.Add(bCustomers);

            if (DatabaseHelper.CurrentUser.IsAdmin)
            {
                Button bReports = UiTheme.MakeButton("📊 التقارير والجرد", UiTheme.DarkNav, 180, 42);
                bReports.Click += (s, e) => EmbedForm("📊 التقارير المالية والأرباح والجرد", new ReportsForm());
                quickBar.Controls.Add(bReports);
            }

            if (prods.Rows.Count == 0)
            {
                Button bDemo = UiTheme.MakeButton("✨ تحميل بيانات تجريبية", UiTheme.Purple, 200, 42);
                bDemo.Click += (s, e) =>
                {
                    DatabaseHelper.SeedDemoData();
                    MessageBox.Show("تم إضافة 10 أصناف تجريبية وعملاء وموردين لتجربة كل شاشات النظام!", "تم بنجاح");
                    ShowDashboard();
                };
                quickBar.Controls.Add(bDemo);
            }

            // جداول التنبيهات
            TableLayoutPanel alertsPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            alertsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            alertsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            alertsPanel.Controls.Add(MakeAlertCard("📉 تنبيهات نواقص المخزون (تحتاج طلب شراء)", lowStockDt, UiTheme.Danger), 0, 0);
            alertsPanel.Controls.Add(MakeAlertCard("⏰ تنبيهات الصلاحية (منتهية أو خلال 30 يوماً)", expiryDt, UiTheme.Purple), 1, 0);

            mainLayout.Controls.Add(cards, 0, 0);
            mainLayout.Controls.Add(quickBar, 0, 1);
            mainLayout.Controls.Add(alertsPanel, 0, 2);

            pnlContent.Controls.Add(mainLayout);
        }

        private Panel MakeKpiCard(string title, string value, Color accent)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(6) };
            Panel strip = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = accent };
            Label lTitle = new Label { Text = title, Dock = DockStyle.Top, Height = 36, Font = UiTheme.BoldFont, ForeColor = Color.DimGray, TextAlign = ContentAlignment.BottomCenter };
            Label lVal = new Label { Text = value, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = accent, TextAlign = ContentAlignment.MiddleCenter };
            p.Controls.Add(lVal);
            p.Controls.Add(lTitle);
            p.Controls.Add(strip);
            return p;
        }

        private Panel MakeAlertCard(string title, DataTable data, Color headerColor)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(6), Padding = new Padding(8) };
            Label lbl = new Label { Text = title, Dock = DockStyle.Top, Height = 36, Font = UiTheme.BoldFont, ForeColor = headerColor, TextAlign = ContentAlignment.MiddleRight };
            DataGridView g = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleGrid(g);
            g.DataSource = data;
            p.Controls.Add(g);
            p.Controls.Add(lbl);
            return p;
        }

        // ==================== شاشة إدارة المخزون والمنتجات ====================
        private void ShowInventory()
        {
            ClearContent();
            lblPageTitle.Text = "📦 إدارة المنتجات والمخزون";
            selectedProductId = null;

            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 215));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // بطاقة الإدخال والتعديل (متوافقة مع تكبير شاشة ويندوز DPI)
            Panel formCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(12), Margin = new Padding(0, 0, 0, 8) };
            TableLayoutPanel grid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 132, ColumnCount = 6, RowCount = 2 };
            for (int i = 0; i < 6; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16.66f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));

            txtBarcode = new TextBox { Dock = DockStyle.Top };
            txtName = new TextBox { Dock = DockStyle.Top };
            cmbCategory = new ComboBox { Dock = DockStyle.Top };
            cmbCategory.Items.AddRange(new object[] { "مواد غذائية", "مشروبات", "ألبان وأجبان", "منظفات", "حلويات", "خضار وفواكه", "أخرى" });
            cmbCategory.SelectedIndex = 0;

            cmbUnit = new ComboBox { Dock = DockStyle.Top };
            cmbUnit.Items.AddRange(new object[] { "حبة", "علبة", "كرتون", "كيس", "عبوة", "كيلو" });
            cmbUnit.SelectedIndex = 0;

            txtCost = new TextBox { Dock = DockStyle.Top, Text = "0" };
            txtPrice = new TextBox { Dock = DockStyle.Top };
            txtQty = new TextBox { Dock = DockStyle.Top };
            txtMinStock = new TextBox { Dock = DockStyle.Top, Text = "5" };
            dtpExpiry = new DateTimePicker { Dock = DockStyle.Top, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false };

            grid.Controls.Add(WrapField("الباركود:", txtBarcode), 0, 0);
            grid.Controls.Add(WrapField("اسم الصنف:", txtName), 1, 0);
            grid.Controls.Add(WrapField("التصنيف:", cmbCategory), 2, 0);
            grid.Controls.Add(WrapField("الوحدة:", cmbUnit), 3, 0);
            grid.Controls.Add(WrapField("سعر التكلفة:", txtCost), 4, 0);
            grid.Controls.Add(WrapField("سعر البيع:", txtPrice), 5, 0);

            grid.Controls.Add(WrapField("الكمية:", txtQty), 0, 1);
            grid.Controls.Add(WrapField("حد النواقص:", txtMinStock), 1, 1);
            grid.Controls.Add(WrapField("تاريخ الصلاحية:", dtpExpiry), 2, 1);

            FlowLayoutPanel btnBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 4, 0, 0) };
            Button btnAdd = UiTheme.MakeButton("➕ إضافة صنف", UiTheme.Success, 145, 38);
            btnAdd.Click += BtnAddProd_Click;

            Button btnEdit = UiTheme.MakeButton("✏️ حفظ التعديل", UiTheme.Primary, 145, 38);
            btnEdit.Click += BtnEditProd_Click;

            Button btnDel = UiTheme.MakeButton("🗑️ حذف محدد", UiTheme.Danger, 135, 38);
            btnDel.Click += BtnDelProd_Click;

            Button btnClear = UiTheme.MakeButton("🔄 تفريغ الحقول", Color.SlateGray, 145, 38);
            btnClear.Click += (s, e) => ClearProductInputs();

            Button btnExportInv = UiTheme.MakeButton("📊 تصدير Excel", Color.Teal, 150, 38);
            btnExportInv.Click += (s, e) => CsvExporter.ExportGrid(dgvProducts, "Inventory");

            if (!DatabaseHelper.CurrentUser.IsAdmin)
            {
                btnAdd.Enabled = btnEdit.Enabled = btnDel.Enabled = false;
            }

            btnBar.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDel, btnClear, btnExportInv });
            formCard.Controls.Add(btnBar);
            formCard.Controls.Add(grid);

            // شريط البحث والفلترة
            FlowLayoutPanel searchBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 6, 0, 0) };
            Label lS = new Label { Text = "🔍 بحث سريع (بالاسم أو الباركود):", AutoSize = true, Padding = new Padding(0, 8, 0, 0), Font = UiTheme.BoldFont };
            txtSearchProd = new TextBox { Width = 280 };
            txtSearchProd.TextChanged += (s, e) => RefreshProductsGrid();

            Label lF = new Label { Text = "تصفية العرض:", AutoSize = true, Padding = new Padding(15, 8, 0, 0), Font = UiTheme.BoldFont };
            cmbFilterProd = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbFilterProd.Items.AddRange(new object[] { "جميع الأصناف", "النواقص فقط", "قريب الانتهاء / منتهي" });
            cmbFilterProd.SelectedIndex = 0;
            cmbFilterProd.SelectedIndexChanged += (s, e) => RefreshProductsGrid();

            searchBar.Controls.AddRange(new Control[] { lS, txtSearchProd, lF, cmbFilterProd });

            // جدول المنتجات
            dgvProducts = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleGrid(dgvProducts);
            dgvProducts.CellClick += DgvProducts_CellClick;

            root.Controls.Add(formCard, 0, 0);
            root.Controls.Add(searchBar, 0, 1);
            root.Controls.Add(dgvProducts, 0, 2);
            pnlContent.Controls.Add(root);

            RefreshProductsGrid();
        }

        private Panel WrapField(string label, Control input)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, Margin = new Padding(5, 2, 5, 2) };
            Label l = new Label
            {
                Text = label,
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.DimGray,
                TextAlign = ContentAlignment.BottomRight
            };
            p.Controls.Add(input);
            p.Controls.Add(l);
            input.BringToFront();
            return p;
        }

        private void ClearProductInputs()
        {
            selectedProductId = null;
            txtBarcode.Clear(); txtName.Clear(); txtCost.Text = "0"; txtPrice.Clear(); txtQty.Clear(); txtMinStock.Text = "5";
            dtpExpiry.Checked = false;
            txtBarcode.Focus();
        }

        private void RefreshProductsGrid()
        {
            var prods = DatabaseHelper.Db.Tables["Products"]!;
            string q = txtSearchProd.Text.Trim().ToLower();
            int filter = cmbFilterProd.SelectedIndex;

            DataTable view = new DataTable();
            view.Columns.Add("الرقم", typeof(int));
            view.Columns.Add("الباركود");
            view.Columns.Add("اسم الصنف");
            view.Columns.Add("التصنيف");
            view.Columns.Add("الوحدة");
            if (DatabaseHelper.CurrentUser.IsAdmin) view.Columns.Add("سعر التكلفة", typeof(double));
            view.Columns.Add("سعر البيع", typeof(double));
            view.Columns.Add("الكمية", typeof(int));
            view.Columns.Add("حد التنبيه", typeof(int));
            view.Columns.Add("تاريخ الصلاحية");

            foreach (DataRow r in prods.Rows)
            {
                string name = r["Name"]?.ToString() ?? "";
                string bc = r["Barcode"]?.ToString() ?? "";
                if (!string.IsNullOrEmpty(q) && !name.ToLower().Contains(q) && !bc.ToLower().Contains(q)) continue;

                int qty = Convert.ToInt32(r["Quantity"]);
                int min = Convert.ToInt32(r["MinStock"]);
                string exp = r["ExpiryDate"]?.ToString() ?? "";

                if (filter == 1 && qty > min) continue;
                if (filter == 2)
                {
                    if (!DateTime.TryParseExact(exp, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) || (d - DateTime.Today).Days > 30)
                        continue;
                }

                if (DatabaseHelper.CurrentUser.IsAdmin)
                    view.Rows.Add(r["Id"], bc, name, r["Category"], r["Unit"], r["CostPrice"], r["Price"], qty, min, exp);
                else
                    view.Rows.Add(r["Id"], bc, name, r["Category"], r["Unit"], r["Price"], qty, min, exp);
            }

            dgvProducts.DataSource = view;
            foreach (DataGridViewRow row in dgvProducts.Rows)
            {
                int qty = Convert.ToInt32(row.Cells["الكمية"].Value);
                int min = Convert.ToInt32(row.Cells["حد التنبيه"].Value);
                if (qty <= min) row.DefaultCellStyle.BackColor = Color.MistyRose;
            }
        }

        private void DgvProducts_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            int id = Convert.ToInt32(dgvProducts.Rows[e.RowIndex].Cells["الرقم"].Value);
            var r = DatabaseHelper.Db.Tables["Products"]!.AsEnumerable().FirstOrDefault(x => Convert.ToInt32(x["Id"]) == id);
            if (r == null) return;

            selectedProductId = id;
            txtBarcode.Text = r["Barcode"]?.ToString();
            txtName.Text = r["Name"]?.ToString();
            cmbCategory.Text = r["Category"]?.ToString();
            cmbUnit.Text = r["Unit"]?.ToString();
            txtCost.Text = r["CostPrice"]?.ToString();
            txtPrice.Text = r["Price"]?.ToString();
            txtQty.Text = r["Quantity"]?.ToString();
            txtMinStock.Text = r["MinStock"]?.ToString();

            string exp = r["ExpiryDate"]?.ToString() ?? "";
            if (DateTime.TryParseExact(exp, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d))
            {
                dtpExpiry.Value = d;
                dtpExpiry.Checked = true;
            }
            else dtpExpiry.Checked = false;
        }

        private void BtnAddProd_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text) ||
                !double.TryParse(txtCost.Text, out double cost) ||
                !double.TryParse(txtPrice.Text, out double price) ||
                !int.TryParse(txtQty.Text, out int qty) ||
                !int.TryParse(txtMinStock.Text, out int min))
            {
                MessageBox.Show("تأكد من ملء الاسم والتكلفة والسعر والكمية بقيم صحيحة.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string bc = string.IsNullOrWhiteSpace(txtBarcode.Text) ? $"BC{DateTime.Now.Ticks % 1000000}" : txtBarcode.Text.Trim();
            var t = DatabaseHelper.Db.Tables["Products"]!;
            if (t.AsEnumerable().Any(r => r["Barcode"]?.ToString() == bc))
            {
                MessageBox.Show("هذا الباركود مسجل مسبقاً لصنف آخر!", "خطأ تكرار", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string exp = dtpExpiry.Checked ? dtpExpiry.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
            t.Rows.Add(null, bc, txtName.Text.Trim(), cmbCategory.Text.Trim(), cmbUnit.Text.Trim(), cost, price, qty, min, exp);
            DatabaseHelper.Save();
            ClearProductInputs();
            RefreshProductsGrid();
            MessageBox.Show("تمت إضافة الصنف للمخزون بنجاح!", "نجاح");
        }

        private void BtnEditProd_Click(object? sender, EventArgs e)
        {
            if (!selectedProductId.HasValue)
            {
                MessageBox.Show("اختر صنفاً من الجدول بالأسفل أولاً لتعديله.", "تنبيه");
                return;
            }
            if (string.IsNullOrWhiteSpace(txtName.Text) ||
                !double.TryParse(txtCost.Text, out double cost) ||
                !double.TryParse(txtPrice.Text, out double price) ||
                !int.TryParse(txtQty.Text, out int qty) ||
                !int.TryParse(txtMinStock.Text, out int min))
            {
                MessageBox.Show("تأكد من صحة القيم المدخلة.", "تنبيه");
                return;
            }

            var t = DatabaseHelper.Db.Tables["Products"]!;
            var r = t.AsEnumerable().FirstOrDefault(x => Convert.ToInt32(x["Id"]) == selectedProductId.Value);
            if (r == null) return;

            r["Barcode"] = txtBarcode.Text.Trim();
            r["Name"] = txtName.Text.Trim();
            r["Category"] = cmbCategory.Text.Trim();
            r["Unit"] = cmbUnit.Text.Trim();
            r["CostPrice"] = cost;
            r["Price"] = price;
            r["Quantity"] = qty;
            r["MinStock"] = min;
            r["ExpiryDate"] = dtpExpiry.Checked ? dtpExpiry.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";

            DatabaseHelper.Save();
            ClearProductInputs();
            RefreshProductsGrid();
            MessageBox.Show("تم تحديث بيانات الصنف بنجاح!", "نجاح");
        }

        private void BtnDelProd_Click(object? sender, EventArgs e)
        {
            if (dgvProducts.SelectedRows.Count == 0)
            {
                MessageBox.Show("اختر صنفاً من الجدول لحذفه.", "تنبيه");
                return;
            }
            if (MessageBox.Show("هل أنت متأكد من حذف الصنف المحدد؟", "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            int id = Convert.ToInt32(dgvProducts.SelectedRows[0].Cells["الرقم"].Value);
            var t = DatabaseHelper.Db.Tables["Products"]!;
            var r = t.AsEnumerable().FirstOrDefault(x => Convert.ToInt32(x["Id"]) == id);
            if (r != null) r.Delete();
            DatabaseHelper.Save();
            ClearProductInputs();
            RefreshProductsGrid();
        }
    }
}