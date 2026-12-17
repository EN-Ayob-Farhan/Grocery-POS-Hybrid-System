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
    public class HeldCartItem
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = "";
        public string Unit { get; set; } = "";
        public double UnitPrice { get; set; }
        public double CostPrice { get; set; }
        public int Quantity { get; set; }
    }

    public class HeldInvoice
    {
        public int HoldNumber { get; set; }
        public string Note { get; set; } = "";
        public DateTime HeldAt { get; set; }
        public double Discount { get; set; }
        public List<HeldCartItem> Items { get; set; } = new List<HeldCartItem>();
        public double Total => Math.Max(0, Items.Sum(i => i.UnitPrice * i.Quantity) - Discount);
    }

    public class SellForm : Form
    {
        private static readonly List<HeldInvoice> HeldInvoices = new List<HeldInvoice>();
        private static int nextHoldNumber = 1;

        private TextBox txtScanBarcode = new TextBox();
        private TextBox txtSearch = new TextBox();
        private FlowLayoutPanel pnlCategories = new FlowLayoutPanel();
        private FlowLayoutPanel pnlCatalog = new FlowLayoutPanel();
        private DataGridView dgvCart = new DataGridView();
        private DataTable cartTable = new DataTable();

        private Button btnRecallHeld = new Button();
        private TextBox txtDiscount = new TextBox();
        private TextBox txtPaid = new TextBox();
        private ComboBox cmbPayMethod = new ComboBox();
        private ComboBox cmbCustomer = new ComboBox();
        private Label lblCustTitle = new Label();
        private Label lblSubTotal = new Label();
        private Label lblGrandTotal = new Label();
        private Label lblChange = new Label();
        private string activeCategory = "الكل";

        public SellForm()
        {
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;
            this.KeyPreview = true;
            this.KeyDown += SellForm_KeyDown;

            InitCartTable();
            BuildPosLayout();
            LoadCategories();
            LoadCatalogCards();
            LoadCustomers();
            UpdateHeldBadge();
        }

        private void SellForm_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F2)
            {
                txtScanBarcode.Focus();
                txtScanBarcode.SelectAll();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F4)
            {
                HoldCurrentInvoice();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F9)
            {
                BtnCheckout_Click(this, EventArgs.Empty);
                e.Handled = true;
            }
        }

        private void InitCartTable()
        {
            cartTable.Columns.Add("ProductId", typeof(int));
            cartTable.Columns.Add("المنتج", typeof(string));
            cartTable.Columns.Add("الوحدة", typeof(string));
            cartTable.Columns.Add("السعر", typeof(double));
            cartTable.Columns.Add("CostPrice", typeof(double));
            cartTable.Columns.Add("الكمية", typeof(int));
            cartTable.Columns.Add("الإجمالي", typeof(double));
        }

        private void BuildPosLayout()
        {
            SplitContainer split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 8,
                BackColor = UiTheme.BgLight
            };
            split.Resize += (s, e) =>
            {
                if (split.Width > 600) split.SplitterDistance = (int)(split.Width * 0.45);
            };

            // ================= الجانب الأيسر: سلة المشتريات والدفع =================
            Panel leftPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(10) };

            Label lblCartTitle = new Label
            {
                Text = "🧾 فاتورة البيع الحالية  (F2 باركود | F4 تعليق | F9 إتمام البيع)",
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = UiTheme.DarkNav,
                TextAlign = ContentAlignment.MiddleRight
            };

            FlowLayoutPanel cartBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 76,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = true,
                Padding = new Padding(0, 2, 0, 2)
            };

            Button bPlus = UiTheme.MakeButton("➕ زيادة", UiTheme.Success, 84, 32);
            bPlus.Click += (s, e) => AdjustSelectedCartQty(1);

            Button bMinus = UiTheme.MakeButton("➖ إنقاص", UiTheme.Warning, 84, 32);
            bMinus.Click += (s, e) => AdjustSelectedCartQty(-1);

            Button bQty = UiTheme.MakeButton("🔢 كمية محددة", UiTheme.Primary, 112, 32);
            bQty.Click += (s, e) => SetCustomQtyForSelected();

            Button bRemove = UiTheme.MakeButton("🗑️ حذف", UiTheme.Danger, 78, 32);
            bRemove.Click += (s, e) => RemoveSelectedCartRow();

            Button bHold = UiTheme.MakeButton("⏸️ تعليق (F4)", UiTheme.Purple, 115, 32);
            bHold.Click += (s, e) => HoldCurrentInvoice();

            btnRecallHeld = UiTheme.MakeButton("📂 المعلقة (0)", UiTheme.DarkNav, 125, 32);
            btnRecallHeld.Click += (s, e) => ShowHeldInvoicesDialog();

            Button bClear = UiTheme.MakeButton("🧹 إفراغ السلة", Color.SlateGray, 108, 32);
            bClear.Click += (s, e) => { cartTable.Rows.Clear(); RecalcTotals(); };

            cartBtns.Controls.AddRange(new Control[] { bPlus, bMinus, bQty, bRemove, bHold, btnRecallHeld, bClear });

            dgvCart.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvCart);
            dgvCart.DataSource = cartTable;
            dgvCart.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) SetCustomQtyForSelected(); };
            dgvCart.DataBindingComplete += (s, e) =>
            {
                if (dgvCart.Columns.Contains("ProductId")) dgvCart.Columns["ProductId"]!.Visible = false;
                if (dgvCart.Columns.Contains("CostPrice")) dgvCart.Columns["CostPrice"]!.Visible = false;
            };

            // لوحة الدفع السفلية
            Panel payPanel = new Panel { Dock = DockStyle.Bottom, Height = 265, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(10) };

            TableLayoutPanel payGrid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 195, ColumnCount = 2, RowCount = 6 };
            payGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            payGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            for (int i = 0; i < 6; i++) payGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

            lblSubTotal = new Label { Text = "0.00", Dock = DockStyle.Fill, Font = UiTheme.BoldFont, TextAlign = ContentAlignment.MiddleLeft };
            txtDiscount = new TextBox { Text = "0", Dock = DockStyle.Fill };
            txtDiscount.TextChanged += (s, e) => RecalcTotals();

            lblGrandTotal = new Label { Text = "0.00", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 13F, FontStyle.Bold), ForeColor = UiTheme.Success, TextAlign = ContentAlignment.MiddleLeft };

            cmbPayMethod = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbPayMethod.Items.AddRange(new object[] { "كاش (نقداً)", "بطاقة إلكترونية", "محفظة إلكترونية", "آجل على الحساب" });
            cmbPayMethod.SelectedIndex = 0;
            cmbPayMethod.SelectedIndexChanged += (s, e) =>
            {
                bool credit = cmbPayMethod.SelectedIndex == 3;
                lblCustTitle.Visible = credit;
                cmbCustomer.Visible = credit;
            };

            lblCustTitle = new Label { Text = "اختر الزبون (للآجل):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Visible = false, Font = UiTheme.BoldFont };
            cmbCustomer = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", ValueMember = "Id", Visible = false };

            Panel paidWrap = new Panel { Dock = DockStyle.Fill };
            txtPaid = new TextBox { Dock = DockStyle.Right, Width = 100 };
            txtPaid.TextChanged += (s, e) => RecalcChange();
            lblChange = new Label { Text = "الباقي: 0", Dock = DockStyle.Fill, Font = UiTheme.BoldFont, ForeColor = UiTheme.Primary, TextAlign = ContentAlignment.MiddleLeft };
            paidWrap.Controls.Add(lblChange);
            paidWrap.Controls.Add(txtPaid);

            payGrid.Controls.Add(lblSubTotal, 0, 0);
            payGrid.Controls.Add(MakeRightLbl("المجموع الفرعي:"), 1, 0);
            payGrid.Controls.Add(txtDiscount, 0, 1);
            payGrid.Controls.Add(MakeRightLbl("الخصم:"), 1, 1);
            payGrid.Controls.Add(lblGrandTotal, 0, 2);
            payGrid.Controls.Add(MakeRightLbl("الإجمالي المطلوب:"), 1, 2);
            payGrid.Controls.Add(cmbPayMethod, 0, 3);
            payGrid.Controls.Add(MakeRightLbl("طريقة الدفع:"), 1, 3);
            payGrid.Controls.Add(cmbCustomer, 0, 4);
            payGrid.Controls.Add(lblCustTitle, 1, 4);
            payGrid.Controls.Add(paidWrap, 0, 5);
            payGrid.Controls.Add(MakeRightLbl("المدفوع / الباقي:"), 1, 5);

            Button btnCheckout = UiTheme.MakeButton("✅ إتمام البيع وطباعة الفاتورة (F9)", UiTheme.Success, 300, 48);
            btnCheckout.Dock = DockStyle.Bottom;
            btnCheckout.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            btnCheckout.Click += BtnCheckout_Click;

            payPanel.Controls.Add(btnCheckout);
            payPanel.Controls.Add(payGrid);

            leftPanel.Controls.Add(dgvCart);
            leftPanel.Controls.Add(cartBtns);
            leftPanel.Controls.Add(lblCartTitle);
            leftPanel.Controls.Add(payPanel);

            // ================= الجانب الأيمن: الباركود والمنتجات =================
            Panel rightPanel = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.BgLight, Padding = new Padding(6) };

            Panel scanBar = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = Color.White, Padding = new Padding(8) };
            Label lBc = new Label { Text = "🔫 باركود:", Dock = DockStyle.Right, Width = 75, Font = UiTheme.BoldFont, TextAlign = ContentAlignment.MiddleRight };
            txtScanBarcode = new TextBox { Dock = DockStyle.Right, Width = 175, BackColor = Color.LightYellow, Font = new Font("Segoe UI", 11F) };
            txtScanBarcode.KeyDown += TxtScanBarcode_KeyDown;

            Label lSr = new Label { Text = "   🔍 بحث:", Dock = DockStyle.Right, Width = 75, Font = UiTheme.BoldFont, TextAlign = ContentAlignment.MiddleRight };
            txtSearch = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11F) };
            txtSearch.TextChanged += (s, e) => LoadCatalogCards();

            scanBar.Controls.Add(txtSearch);
            scanBar.Controls.Add(lSr);
            scanBar.Controls.Add(txtScanBarcode);
            scanBar.Controls.Add(lBc);

            pnlCategories.Dock = DockStyle.Top;
            pnlCategories.Height = 46;
            pnlCategories.FlowDirection = FlowDirection.RightToLeft;
            pnlCategories.WrapContents = false;
            pnlCategories.AutoScroll = true;
            pnlCategories.Padding = new Padding(0, 6, 0, 4);

            pnlCatalog.Dock = DockStyle.Fill;
            pnlCatalog.AutoScroll = true;
            pnlCatalog.FlowDirection = FlowDirection.RightToLeft;
            pnlCatalog.Padding = new Padding(4);

            rightPanel.Controls.Add(pnlCatalog);
            rightPanel.Controls.Add(pnlCategories);
            rightPanel.Controls.Add(scanBar);

            split.Panel1.Controls.Add(leftPanel);
            split.Panel2.Controls.Add(rightPanel);
            this.Controls.Add(split);
        }

        private Label MakeRightLbl(string text) => new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = UiTheme.BoldFont };

        private void UpdateHeldBadge()
        {
            btnRecallHeld.Text = $"📂 المعلقة ({HeldInvoices.Count})";
            btnRecallHeld.BackColor = HeldInvoices.Count > 0 ? UiTheme.Warning : UiTheme.DarkNav;
        }

        private void HoldCurrentInvoice()
        {
            if (cartTable.Rows.Count == 0)
            {
                MessageBox.Show("السلة فارغة — لا توجد فاتورة لتعليقها.", "تنبيه");
                return;
            }

            var held = new HeldInvoice
            {
                HoldNumber = nextHoldNumber++,
                HeldAt = DateTime.Now,
                Discount = GetDiscount(),
                Note = $"معلقة #{nextHoldNumber - 1} ({cartTable.Rows.Count} أصناف)"
            };

            foreach (DataRow r in cartTable.Rows)
            {
                held.Items.Add(new HeldCartItem
                {
                    ProductId = Convert.ToInt32(r["ProductId"]),
                    Name = r["المنتج"]?.ToString() ?? "",
                    Unit = r["الوحدة"]?.ToString() ?? "",
                    UnitPrice = Convert.ToDouble(r["السعر"]),
                    CostPrice = Convert.ToDouble(r["CostPrice"]),
                    Quantity = Convert.ToInt32(r["الكمية"])
                });
            }

            HeldInvoices.Add(held);
            cartTable.Rows.Clear();
            txtDiscount.Text = "0";
            txtPaid.Clear();
            RecalcTotals();
            UpdateHeldBadge();

            MessageBox.Show($"تم تعليق الفاتورة رقم ({held.HoldNumber}) بنجاح! يمكنك استرجاعها في أي وقت من زر (المعلقة).", "تم التعليق");
            txtScanBarcode.Focus();
        }

        private void ShowHeldInvoicesDialog()
        {
            if (HeldInvoices.Count == 0)
            {
                MessageBox.Show("لا توجد فواتير معلقة حالياً.", "تنبيه");
                return;
            }

            string curr = DatabaseHelper.GetSetting("Currency", "ريال");
            using var dlg = new Form
            {
                Text = "📂 الفواتير المعلقة (استرجاع أو حذف)",
                Width = 560,
                Height = 380,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                RightToLeft = RightToLeft.Yes,
                Font = UiTheme.MainFont,
                BackColor = Color.White
            };

            DataGridView g = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleGrid(g);

            void BindHeld()
            {
                DataTable dt = new DataTable();
                dt.Columns.Add("الرقم", typeof(int));
                dt.Columns.Add("الوقت");
                dt.Columns.Add("عدد الأصناف", typeof(int));
                dt.Columns.Add($"الإجمالي ({curr})", typeof(double));

                foreach (var h in HeldInvoices)
                    dt.Rows.Add(h.HoldNumber, h.HeldAt.ToString("hh:mm:ss tt"), h.Items.Count, h.Total);
                g.DataSource = dt;
            }
            BindHeld();

            FlowLayoutPanel bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 54, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
            Button bRestore = UiTheme.MakeButton("↩️ استرجاع الفاتورة للسلة", UiTheme.Success, 190, 36);
            bRestore.Click += (s, e) =>
            {
                if (g.SelectedRows.Count == 0) return;
                int num = Convert.ToInt32(g.SelectedRows[0].Cells["الرقم"].Value);
                var target = HeldInvoices.FirstOrDefault(x => x.HoldNumber == num);
                if (target == null) return;

                if (cartTable.Rows.Count > 0 &&
                    MessageBox.Show("السلة الحالية تحتوي على أصناف؛ هل تريد استبدالها بالفاتورة المعلقة؟", "تأكيد", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    return;

                cartTable.Rows.Clear();
                foreach (var item in target.Items)
                {
                    var prod = DatabaseHelper.Db.Tables["Products"]!.AsEnumerable().FirstOrDefault(p => Convert.ToInt32(p["Id"]) == item.ProductId);
                    int avail = prod != null ? Convert.ToInt32(prod["Quantity"]) : 0;
                    int qty = Math.Min(item.Quantity, avail);
                    if (qty > 0)
                        cartTable.Rows.Add(item.ProductId, item.Name, item.Unit, item.UnitPrice, item.CostPrice, qty, qty * item.UnitPrice);
                }

                txtDiscount.Text = target.Discount.ToString(CultureInfo.InvariantCulture);
                HeldInvoices.Remove(target);
                RecalcTotals();
                UpdateHeldBadge();
                dlg.Close();
            };

            Button bDel = UiTheme.MakeButton("🗑️ حذف المعلقة", UiTheme.Danger, 130, 36);
            bDel.Click += (s, e) =>
            {
                if (g.SelectedRows.Count == 0) return;
                int num = Convert.ToInt32(g.SelectedRows[0].Cells["الرقم"].Value);
                HeldInvoices.RemoveAll(x => x.HoldNumber == num);
                UpdateHeldBadge();
                if (HeldInvoices.Count == 0) dlg.Close();
                else BindHeld();
            };

            Button bClose = UiTheme.MakeButton("إغلاق", Color.SlateGray, 95, 36);
            bClose.Click += (s, e) => dlg.Close();

            bar.Controls.AddRange(new Control[] { bRestore, bDel, bClose });
            dlg.Controls.Add(g);
            dlg.Controls.Add(bar);
            dlg.ShowDialog();
        }

        private void SetCustomQtyForSelected()
        {
            if (dgvCart.SelectedRows.Count == 0)
            {
                MessageBox.Show("اختر صنفاً من السلة أولاً لتحديد كميته.", "تنبيه");
                return;
            }

            int idx = dgvCart.SelectedRows[0].Index;
            DataRow row = cartTable.Rows[idx];
            int pid = Convert.ToInt32(row["ProductId"]);
            string name = row["المنتج"]?.ToString() ?? "";
            int currentQty = Convert.ToInt32(row["الكمية"]);

            var prod = DatabaseHelper.Db.Tables["Products"]!.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["Id"]) == pid);
            int avail = prod != null ? Convert.ToInt32(prod["Quantity"]) : 0;

            using var dlg = new Form
            {
                Text = "تحديد الكمية السريعة",
                Width = 340,
                Height = 180,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                RightToLeft = RightToLeft.Yes,
                Font = UiTheme.MainFont
            };
            Label lbl = new Label { Text = $"الصنف: {name}  (المتاح: {avail})", Left = 20, Top = 16, Width = 285, Font = UiTheme.BoldFont };
            NumericUpDown nud = new NumericUpDown
            {
                Left = 20, Top = 48, Width = 285,
                Minimum = 1,
                Maximum = Math.Max(1, avail),
                Value = Math.Min(Math.Max(1, currentQty), Math.Max(1, avail)),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Center
            };
            Button btnOk = UiTheme.MakeButton("✅ تطبيق الكمية", UiTheme.Success, 140, 36);
            btnOk.Left = 90; btnOk.Top = 92;
            btnOk.Click += (s, e) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); };

            dlg.Controls.AddRange(new Control[] { lbl, nud, btnOk });
            dlg.AcceptButton = btnOk;

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                int newQty = (int)nud.Value;
                row["الكمية"] = newQty;
                row["الإجمالي"] = newQty * Convert.ToDouble(row["السعر"]);
                RecalcTotals();
            }
        }

        private void LoadCategories()
        {
            pnlCategories.Controls.Clear();
            var cats = DatabaseHelper.Db.Tables["Products"]!.AsEnumerable()
                .Select(r => r["Category"]?.ToString() ?? "أخرى")
                .Distinct()
                .ToList();
            cats.Insert(0, "الكل");

            foreach (var c in cats)
            {
                Button b = UiTheme.MakeButton(c, c == activeCategory ? UiTheme.Primary : UiTheme.DarkNav, 110, 32);
                b.Margin = new Padding(4, 0, 4, 0);
                b.Click += (s, e) => { activeCategory = c; LoadCategories(); LoadCatalogCards(); };
                pnlCategories.Controls.Add(b);
            }
        }

        private void LoadCatalogCards()
        {
            pnlCatalog.Controls.Clear();
            string curr = DatabaseHelper.GetSetting("Currency", "ريال");
            string q = txtSearch.Text.Trim().ToLower();
            var prods = DatabaseHelper.Db.Tables["Products"]!;

            foreach (DataRow r in prods.Rows)
            {
                string cat = r["Category"]?.ToString() ?? "";
                string name = r["Name"]?.ToString() ?? "";
                string bc = r["Barcode"]?.ToString() ?? "";

                if (activeCategory != "الكل" && cat != activeCategory) continue;
                if (!string.IsNullOrEmpty(q) && !name.ToLower().Contains(q) && !bc.ToLower().Contains(q)) continue;

                int id = Convert.ToInt32(r["Id"]);
                double price = Convert.ToDouble(r["Price"]);
                int stock = Convert.ToInt32(r["Quantity"]);
                string unit = r["Unit"]?.ToString() ?? "حبة";

                Button card = new Button
                {
                    Width = 155,
                    Height = 105,
                    BackColor = stock > 0 ? Color.White : Color.MistyRose,
                    FlatStyle = FlatStyle.Flat,
                    Margin = new Padding(6),
                    Cursor = Cursors.Hand,
                    Font = UiTheme.BoldFont,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Text = $"{name}\n({unit})\n💵 {price:N0} {curr}\nالمتاح: {stock}"
                };
                card.FlatAppearance.BorderColor = stock > 0 ? Color.LightGray : UiTheme.Danger;
                card.FlatAppearance.BorderSize = 1;
                card.Click += (s, e) => AddProductToCart(id);
                pnlCatalog.Controls.Add(card);
            }
        }

        private void LoadCustomers()
        {
            var custs = DatabaseHelper.Db.Tables["Customers"]!;
            DataTable dt = new DataTable();
            dt.Columns.Add("Id", typeof(int));
            dt.Columns.Add("Name", typeof(string));
            foreach (DataRow r in custs.Rows) dt.Rows.Add(r["Id"], r["Name"]);
            cmbCustomer.DataSource = dt;
        }

        private void TxtScanBarcode_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter || string.IsNullOrWhiteSpace(txtScanBarcode.Text)) return;
            e.SuppressKeyPress = true;
            string bc = txtScanBarcode.Text.Trim();
            var prod = DatabaseHelper.Db.Tables["Products"]!.AsEnumerable().FirstOrDefault(r => r["Barcode"]?.ToString() == bc);
            if (prod != null)
            {
                AddProductToCart(Convert.ToInt32(prod["Id"]));
                txtScanBarcode.Clear();
            }
            else
            {
                MessageBox.Show("لم يتم العثور على صنف بهذا الباركود!", "تنبيه");
                txtScanBarcode.SelectAll();
            }
        }

        private void AddProductToCart(int productId)
        {
            var prod = DatabaseHelper.Db.Tables["Products"]!.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["Id"]) == productId);
            if (prod == null) return;

            int available = Convert.ToInt32(prod["Quantity"]);
            if (available <= 0)
            {
                MessageBox.Show("هذا الصنف نفد من المخزون!", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var existing = cartTable.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["ProductId"]) == productId);
            if (existing != null)
            {
                int newQty = Convert.ToInt32(existing["الكمية"]) + 1;
                if (newQty > available)
                {
                    MessageBox.Show($"الكمية المطلوبة أكبر من المتاح بالمخزون ({available})!", "تنبيه");
                    return;
                }
                existing["الكمية"] = newQty;
                existing["الإجمالي"] = newQty * Convert.ToDouble(existing["السعر"]);
            }
            else
            {
                double price = Convert.ToDouble(prod["Price"]);
                double cost = Convert.ToDouble(prod["CostPrice"]);
                cartTable.Rows.Add(productId, prod["Name"], prod["Unit"], price, cost, 1, price);
            }

            RecalcTotals();
        }

        private void AdjustSelectedCartQty(int delta)
        {
            if (dgvCart.SelectedRows.Count == 0) return;
            int idx = dgvCart.SelectedRows[0].Index;
            DataRow row = cartTable.Rows[idx];
            int pid = Convert.ToInt32(row["ProductId"]);
            int newQty = Convert.ToInt32(row["الكمية"]) + delta;

            if (newQty <= 0)
            {
                cartTable.Rows.RemoveAt(idx);
            }
            else
            {
                var prod = DatabaseHelper.Db.Tables["Products"]!.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["Id"]) == pid);
                int avail = prod != null ? Convert.ToInt32(prod["Quantity"]) : 0;
                if (newQty > avail)
                {
                    MessageBox.Show($"المخزون المتاح فقط ({avail})!", "تنبيه");
                    return;
                }
                row["الكمية"] = newQty;
                row["الإجمالي"] = newQty * Convert.ToDouble(row["السعر"]);
            }
            RecalcTotals();
        }

        private void RemoveSelectedCartRow()
        {
            if (dgvCart.SelectedRows.Count == 0) return;
            cartTable.Rows.RemoveAt(dgvCart.SelectedRows[0].Index);
            RecalcTotals();
        }

        private double GetSubTotal() => cartTable.AsEnumerable().Sum(r => Convert.ToDouble(r["الإجمالي"]));
        private double GetDiscount() => double.TryParse(txtDiscount.Text, out double d) && d >= 0 ? d : 0;
        private double GetGrandTotal() => Math.Max(0, GetSubTotal() - GetDiscount());

        private void RecalcTotals()
        {
            string curr = DatabaseHelper.GetSetting("Currency", "ريال");
            lblSubTotal.Text = $"{GetSubTotal():N2} {curr}";
            lblGrandTotal.Text = $"{GetGrandTotal():N2} {curr}";
            RecalcChange();
        }

        private void RecalcChange()
        {
            string curr = DatabaseHelper.GetSetting("Currency", "ريال");
            double grand = GetGrandTotal();
            double paid = double.TryParse(txtPaid.Text, out double p) ? p : grand;
            double change = Math.Max(0, paid - grand);
            lblChange.Text = $"الباقي: {change:N2} {curr}";
        }

        private void BtnCheckout_Click(object? sender, EventArgs e)
        {
            if (cartTable.Rows.Count == 0)
            {
                MessageBox.Show("سلة المشتريات فارغة! اختر أصنافاً أولاً.", "تنبيه");
                return;
            }

            bool isCredit = cmbPayMethod.SelectedIndex == 3;
            if (isCredit && (cmbCustomer.SelectedValue == null || cmbCustomer.SelectedValue is DataRowView))
            {
                MessageBox.Show("اختر الزبون أولاً للبيع بالآجل (أو أضفه من شاشة العملاء).", "تنبيه");
                return;
            }

            double subTotal = GetSubTotal();
            double discount = GetDiscount();
            double grandTotal = GetGrandTotal();
            double paid = string.IsNullOrWhiteSpace(txtPaid.Text) ? grandTotal : (double.TryParse(txtPaid.Text, out double p) ? p : grandTotal);
            double change = Math.Max(0, paid - grandTotal);
            double totalCost = cartTable.AsEnumerable().Sum(r => Convert.ToDouble(r["CostPrice"]) * Convert.ToInt32(r["الكمية"]));
            double profit = grandTotal - totalCost;

            string invNo = DatabaseHelper.NextInvoiceNo();
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            string payMethod = cmbPayMethod.SelectedItem?.ToString() ?? "كاش (نقداً)";
            object custId = isCredit ? Convert.ToInt32(cmbCustomer.SelectedValue) : DBNull.Value;
            string custName = isCredit ? cmbCustomer.Text : "عميل نقدي";

            var salesTbl = DatabaseHelper.Db.Tables["Sales"]!;
            DataRow saleRow = salesTbl.Rows.Add(null, invNo, DatabaseHelper.CurrentUser.FullName, custId, custName, payMethod, subTotal, discount, grandTotal, paid, change, totalCost, profit, now);
            int saleId = Convert.ToInt32(saleRow["Id"]);

            var itemsTbl = DatabaseHelper.Db.Tables["SaleItems"]!;
            var prodsTbl = DatabaseHelper.Db.Tables["Products"]!;
            StringBuilder receipt = new StringBuilder();
            string store = AppConfig.StoreName;
            string phone = DatabaseHelper.GetSetting("StorePhone", "");
            string curr = DatabaseHelper.GetSetting("Currency", "ريال");

            receipt.AppendLine($"========== {store} ==========");
            if (!string.IsNullOrEmpty(phone)) receipt.AppendLine($"هاتف: {phone}");
            receipt.AppendLine($"رقم الفاتورة: {invNo}   |   التاريخ: {now}");
            receipt.AppendLine($"الكاشير: {DatabaseHelper.CurrentUser.FullName}   |   العميل: {custName}");
            receipt.AppendLine($"طريقة الدفع: {payMethod}");
            receipt.AppendLine("--------------------------------------------------");

            foreach (DataRow cr in cartTable.Rows)
            {
                int pid = Convert.ToInt32(cr["ProductId"]);
                int qty = Convert.ToInt32(cr["الكمية"]);
                double uPrice = Convert.ToDouble(cr["السعر"]);
                double uCost = Convert.ToDouble(cr["CostPrice"]);
                double lTotal = Convert.ToDouble(cr["الإجمالي"]);
                string pName = cr["المنتج"]?.ToString() ?? "";
                string unit = cr["الوحدة"]?.ToString() ?? "";

                itemsTbl.Rows.Add(null, saleId, pid, pName, unit, qty, uPrice, uCost, lTotal);

                var prod = prodsTbl.AsEnumerable().FirstOrDefault(r => Convert.ToInt32(r["Id"]) == pid);
                if (prod != null) prod["Quantity"] = Math.Max(0, Convert.ToInt32(prod["Quantity"]) - qty);

                receipt.AppendLine($"{pName} ({unit})  ×  {qty}  =  {lTotal:N2} {curr}");
            }

            if (isCredit)
            {
                DatabaseHelper.Db.Tables["CustomerLedger"]!.Rows.Add(null, Convert.ToInt32(custId), "دين", grandTotal, $"فاتورة رقم {invNo}", now);
            }

            DatabaseHelper.Save();

            receipt.AppendLine("--------------------------------------------------");
            receipt.AppendLine($"المجموع الفرعي: {subTotal:N2} {curr}");
            if (discount > 0) receipt.AppendLine($"الخصم: {discount:N2} {curr}");
            receipt.AppendLine($"الإجمالي النهائي: {grandTotal:N2} {curr}");
            receipt.AppendLine($"المدفوع: {paid:N2} {curr}   |   الباقي: {change:N2} {curr}");
            receipt.AppendLine("==================================================");
            receipt.AppendLine(AppConfig.ReceiptFooter);

            cartTable.Rows.Clear();
            txtDiscount.Text = "0";
            txtPaid.Clear();
            RecalcTotals();
            LoadCatalogCards();

            if (MessageBox.Show($"تمت عملية البيع بنجاح! (رقم الفاتورة: {invNo})\nهل تريد معاينة / طباعة الفاتورة؟", "نجاح البيع", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                DatabaseHelper.PrintTextDocument($"فاتورة {invNo}", receipt.ToString());
            }
            txtScanBarcode.Focus();
        }
    }
}