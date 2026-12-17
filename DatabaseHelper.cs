using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GrocerySystem
{
    public class UserSession
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "مدير النظام";
        public bool IsAdmin => Role == "مدير النظام";
    }

    public static class UiTheme
    {
        public static readonly Color DarkNav = Color.FromArgb(30, 41, 59);
        public static readonly Color DarkNavHover = Color.FromArgb(51, 65, 85);
        public static readonly Color Primary = Color.FromArgb(37, 99, 235);
        public static readonly Color Success = Color.FromArgb(22, 163, 74);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color Warning = Color.FromArgb(217, 119, 6);
        public static readonly Color Purple = Color.FromArgb(124, 58, 237);
        public static readonly Color BgLight = Color.FromArgb(241, 245, 249);
        public static readonly Color CardWhite = Color.White;
        public static readonly Color TextDark = Color.FromArgb(15, 23, 42);
        public static readonly Font MainFont = new Font("Segoe UI", 10F, FontStyle.Regular);
        public static readonly Font BoldFont = new Font("Segoe UI", 10F, FontStyle.Bold);
        public static readonly Font TitleFont = new Font("Segoe UI", 14F, FontStyle.Bold);

        public static Button MakeButton(string text, Color backColor, int width = 140, int height = 38)
        {
            var btn = new Button
            {
                Text = text,
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = BoldFont,
                Width = width,
                Height = height,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        public static void StyleGrid(DataGridView dgv)
        {
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.None;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = DarkNav;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Font = BoldFont;
            dgv.ColumnHeadersHeight = 36;
            dgv.DefaultCellStyle.Font = MainFont;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            dgv.DefaultCellStyle.SelectionForeColor = TextDark;
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgv.RowTemplate.Height = 32;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.RowHeadersVisible = false;
        }
    }

    public static class DatabaseHelper
    {
        // إذا كان لسيرفرك اسم خاص في SSMS يمكنك كتابته هنا (مثل DESKTOP-123\SQLEXPRESS) وإلا اتركه فارغاً للاكتشاف التلقائي
        public static string CustomServerName = "";

        public static string ConnectionString { get; private set; } = "";
        public static UserSession CurrentUser { get; set; } = new UserSession();
        public static string DataFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "GrocerySystemPro");
        public static string DbPath => $"SQL Server -> {ConnectionString}";
        public static DataSet Db { get; private set; } = new DataSet("GroceryDB");

        private static readonly string[] TableNames =
        {
            "Users", "Settings", "Products", "Sales", "SaleItems",
            "Customers", "CustomerLedger", "Suppliers", "Purchases", "Returns"
        };

        public static void InitializeDatabase()
        {
            if (!Directory.Exists(DataFolder))
                Directory.CreateDirectory(DataFolder);

            DetectSqlServer();
            LoadAllTablesFromSql();
        }

        private static void DetectSqlServer()
        {
            // 1. محاولة الاتصال بالإعداد المحفوظ (أوفلاين أو أونلاين)
            if (AppConfig.HasSavedConfig())
            {
                var saved = AppConfig.Load();
                if (AppConfig.TestConnection(saved, out _))
                {
                    ConnectionString = AppConfig.BuildConnectionString(saved, 15);
                    return;
                }
            }

            // 2. اكتشاف تلقائي للوضع المحلي (أوفلاين) عند أول تشغيل
            var candidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(CustomServerName)) candidates.Add(CustomServerName);
            candidates.Add(".");
            candidates.Add(@".\SQLEXPRESS");
            candidates.Add(@"(localdb)\MSSQLLocalDB");
            candidates.Add("localhost");
            candidates.Add(@"localhost\SQLEXPRESS");

            foreach (var srv in candidates)
            {
                var testCfg = new ConnectionSettings
                {
                    Mode = "Offline",
                    ServerName = srv,
                    DatabaseName = "GroceryDB",
                    UseWindowsAuth = true
                };
                if (AppConfig.TestConnection(testCfg, out _))
                {
                    AppConfig.Save(testCfg);
                    ConnectionString = AppConfig.BuildConnectionString(testCfg, 15);
                    return;
                }
            }

            // 3. فتح شاشة إعداد السيرفر عند تعذر الاكتشاف التلقائي
            using var form = new ServerConfigForm();
            if (form.ShowDialog() == DialogResult.OK)
            {
                ConnectionString = AppConfig.BuildConnectionString(AppConfig.Current, 15);
                return;
            }

            Environment.Exit(1);
        }

        public static void ReconnectFromConfig()
        {
            var cfg = AppConfig.Load();
            ConnectionString = AppConfig.BuildConnectionString(cfg, 15);
            LoadAllTablesFromSql();
        }

        public static void LoadAllTablesFromSql()
        {
            Db.Tables.Clear();
            using var con = new SqlConnection(ConnectionString);
            con.Open();

            foreach (var tbl in TableNames)
            {
                var dt = new DataTable(tbl);
                using var da = new SqlDataAdapter($"SELECT * FROM {tbl}", con);
                da.Fill(dt);

                if (dt.Columns.Contains("Id"))
                {
                    var idCol = dt.Columns["Id"]!;
                    idCol.ReadOnly = false;
                    idCol.AutoIncrement = true;
                    idCol.AutoIncrementSeed = -1;
                    idCol.AutoIncrementStep = -1;
                }
                Db.Tables.Add(dt);
            }
        }

        public static void Save()
        {
            using var con = new SqlConnection(ConnectionString);
            con.Open();

            bool triggeredStockChange = false;
            var saleIdMap = new Dictionary<int, int>();

            // 1. Settings (sp_UpsertSetting)
            foreach (DataRow r in Db.Tables["Settings"]!.Rows)
            {
                if (r.RowState == DataRowState.Added || r.RowState == DataRowState.Modified)
                {
                    ExecProc(con, "sp_UpsertSetting",
                        ("@Key", r["Key"]?.ToString() ?? ""),
                        ("@Value", r["Value"]?.ToString() ?? ""));
                }
            }

            // 2. Users (sp_AddUser / sp_DeleteUser)
            foreach (DataRow r in Db.Tables["Users"]!.Rows)
            {
                if (r.RowState == DataRowState.Added)
                    ExecProc(con, "sp_AddUser",
                        ("@Username", r["Username"]), ("@Password", r["Password"]),
                        ("@FullName", r["FullName"]), ("@Role", r["Role"]));
                else if (r.RowState == DataRowState.Deleted)
                    ExecProc(con, "sp_DeleteUser", ("@Id", Convert.ToInt32(r["Id", DataRowVersion.Original])));
            }

            // 3. Customers (sp_AddCustomer)
            foreach (DataRow r in Db.Tables["Customers"]!.Rows)
            {
                if (r.RowState == DataRowState.Added)
                    ExecProc(con, "sp_AddCustomer",
                        ("@Name", r["Name"]), ("@Phone", r["Phone"]), ("@Address", r["Address"]));
            }

            // 4. CustomerLedger (sp_AddCustomerLedger)
            foreach (DataRow r in Db.Tables["CustomerLedger"]!.Rows)
            {
                if (r.RowState == DataRowState.Added)
                    ExecProc(con, "sp_AddCustomerLedger",
                        ("@CustomerId", Convert.ToInt32(r["CustomerId"])),
                        ("@TransactionType", r["TransactionType"]),
                        ("@Amount", Convert.ToDouble(r["Amount"])),
                        ("@Notes", r["Notes"]), ("@TransDate", r["TransDate"]));
            }

            // 5. Suppliers (sp_AddSupplier)
            foreach (DataRow r in Db.Tables["Suppliers"]!.Rows)
            {
                if (r.RowState == DataRowState.Added)
                    ExecProc(con, "sp_AddSupplier",
                        ("@Name", r["Name"]), ("@Phone", r["Phone"]), ("@Company", r["Company"]));
            }

            // 6. Purchases (sp_AddPurchase -> يفعل تريجر trg_AddStockOnPurchase)
            foreach (DataRow r in Db.Tables["Purchases"]!.Rows)
            {
                if (r.RowState == DataRowState.Added)
                {
                    triggeredStockChange = true;
                    ExecProc(con, "sp_AddPurchase",
                        ("@SupplierId", Convert.ToInt32(r["SupplierId"])), ("@SupplierName", r["SupplierName"]),
                        ("@ProductId", Convert.ToInt32(r["ProductId"])), ("@ProductName", r["ProductName"]),
                        ("@Quantity", Convert.ToInt32(r["Quantity"])), ("@UnitCost", Convert.ToDouble(r["UnitCost"])),
                        ("@TotalCost", Convert.ToDouble(r["TotalCost"])), ("@PurchaseDate", r["PurchaseDate"]));
                }
            }

            // 7. Sales (sp_CreateSale)
            foreach (DataRow r in Db.Tables["Sales"]!.Rows)
            {
                if (r.RowState == DataRowState.Added)
                {
                    int tempId = Convert.ToInt32(r["Id"]);
                    object cid = r["CustomerId"] == DBNull.Value ? DBNull.Value : Convert.ToInt32(r["CustomerId"]);
                    int realId = Convert.ToInt32(ExecProcScalar(con, "sp_CreateSale",
                        ("@InvoiceNo", r["InvoiceNo"]), ("@Cashier", r["Cashier"]),
                        ("@CustomerId", cid), ("@CustomerName", r["CustomerName"]),
                        ("@PaymentMethod", r["PaymentMethod"]), ("@SubTotal", Convert.ToDouble(r["SubTotal"])),
                        ("@Discount", Convert.ToDouble(r["Discount"])), ("@Total", Convert.ToDouble(r["Total"])),
                        ("@PaidAmount", Convert.ToDouble(r["PaidAmount"])), ("@ChangeAmount", Convert.ToDouble(r["ChangeAmount"])),
                        ("@TotalCost", Convert.ToDouble(r["TotalCost"])), ("@Profit", Convert.ToDouble(r["Profit"])),
                        ("@SaleDate", r["SaleDate"])));
                    saleIdMap[tempId] = realId;
                }
            }

            // 8. SaleItems (sp_AddSaleItem -> يفعل تريجر trg_DeductStockOnSale)
            foreach (DataRow r in Db.Tables["SaleItems"]!.Rows)
            {
                if (r.RowState == DataRowState.Added)
                {
                    triggeredStockChange = true;
                    int rawSid = Convert.ToInt32(r["SaleId"]);
                    int realSid = saleIdMap.TryGetValue(rawSid, out int mapped) ? mapped : rawSid;
                    ExecProc(con, "sp_AddSaleItem",
                        ("@SaleId", realSid), ("@ProductId", Convert.ToInt32(r["ProductId"])),
                        ("@ProductName", r["ProductName"]), ("@Unit", r["Unit"]),
                        ("@Quantity", Convert.ToInt32(r["Quantity"])), ("@UnitPrice", Convert.ToDouble(r["UnitPrice"])),
                        ("@CostPrice", Convert.ToDouble(r["CostPrice"])), ("@LineTotal", Convert.ToDouble(r["LineTotal"])));
                }
            }

            // 9. Returns (sp_ProcessReturn -> يفعل تريجر trg_RestoreStockOnReturn)
            foreach (DataRow r in Db.Tables["Returns"]!.Rows)
            {
                if (r.RowState == DataRowState.Added)
                {
                    triggeredStockChange = true;
                    ExecProc(con, "sp_ProcessReturn",
                        ("@SaleId", Convert.ToInt32(r["SaleId"])), ("@InvoiceNo", r["InvoiceNo"]),
                        ("@ProductId", Convert.ToInt32(r["ProductId"])), ("@ProductName", r["ProductName"]),
                        ("@ReturnedQty", Convert.ToInt32(r["ReturnedQty"])), ("@RefundAmount", Convert.ToDouble(r["RefundAmount"])),
                        ("@ReturnType", r["ReturnType"]), ("@ReturnDate", r["ReturnDate"]), ("@Cashier", r["Cashier"]));
                }
            }

            // 10. Products (sp_AddProduct / sp_UpdateProduct / sp_DeleteProduct -> يفعل تريجر trg_Products_Audit)
            if (!triggeredStockChange)
            {
                foreach (DataRow r in Db.Tables["Products"]!.Rows)
                {
                    if (r.RowState == DataRowState.Added)
                        ExecProc(con, "sp_AddProduct",
                            ("@Barcode", r["Barcode"]), ("@Name", r["Name"]), ("@Category", r["Category"]),
                            ("@Unit", r["Unit"]), ("@CostPrice", Convert.ToDouble(r["CostPrice"])),
                            ("@Price", Convert.ToDouble(r["Price"])), ("@Quantity", Convert.ToInt32(r["Quantity"])),
                            ("@MinStock", Convert.ToInt32(r["MinStock"])), ("@ExpiryDate", r["ExpiryDate"] ?? ""));
                    else if (r.RowState == DataRowState.Modified)
                        ExecProc(con, "sp_UpdateProduct",
                            ("@Id", Convert.ToInt32(r["Id"])), ("@Barcode", r["Barcode"]), ("@Name", r["Name"]),
                            ("@Category", r["Category"]), ("@Unit", r["Unit"]), ("@CostPrice", Convert.ToDouble(r["CostPrice"])),
                            ("@Price", Convert.ToDouble(r["Price"])), ("@Quantity", Convert.ToInt32(r["Quantity"])),
                            ("@MinStock", Convert.ToInt32(r["MinStock"])), ("@ExpiryDate", r["ExpiryDate"] ?? ""));
                    else if (r.RowState == DataRowState.Deleted)
                        ExecProc(con, "sp_DeleteProduct", ("@Id", Convert.ToInt32(r["Id", DataRowVersion.Original])));
                }
            }

            // تحديث البيانات مباشرة من SQL Server بعد تنفيذ البروسيجرز والتريجرز
            LoadAllTablesFromSql();
        }

        private static void ExecProc(SqlConnection con, string procName, params (string Name, object? Value)[] parameters)
        {
            using var cmd = new SqlCommand(procName, con) { CommandType = CommandType.StoredProcedure };
            foreach (var p in parameters)
                cmd.Parameters.AddWithValue(p.Name, p.Value ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        private static object? ExecProcScalar(SqlConnection con, string procName, params (string Name, object? Value)[] parameters)
        {
            using var cmd = new SqlCommand(procName, con) { CommandType = CommandType.StoredProcedure };
            foreach (var p in parameters)
                cmd.Parameters.AddWithValue(p.Name, p.Value ?? DBNull.Value);
            return cmd.ExecuteScalar();
        }

        public static void SeedDemoData()
        {
            var prods = Db.Tables["Products"]!;
            if (prods.Rows.Count == 0)
            {
                string nextYear = DateTime.Today.AddMonths(10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                string soon = DateTime.Today.AddDays(12).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                string expired = DateTime.Today.AddDays(-5).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                prods.Rows.Add(null, "1001", "أرز بسمتي 5 كيلو", "مواد غذائية", "كيس", 4500.0, 5500.0, 40, 10, nextYear);
                prods.Rows.Add(null, "1002", "سكر أبيض 2 كيلو", "مواد غذائية", "كيس", 1200.0, 1500.0, 35, 10, nextYear);
                prods.Rows.Add(null, "1003", "زيت طبخ 1.5 لتر", "مواد غذائية", "عبوة", 1800.0, 2200.0, 6, 10, nextYear);
                prods.Rows.Add(null, "1004", "حليب طازج 1 لتر", "ألبان وأجبان", "علبة", 650.0, 850.0, 18, 8, soon);
                prods.Rows.Add(null, "1005", "زبادي طازج", "ألبان وأجبان", "حبة", 150.0, 250.0, 12, 10, expired);
                prods.Rows.Add(null, "1006", "مياه معدنية كرتون", "مشروبات", "كرتون", 1400.0, 1800.0, 50, 15, nextYear);
                prods.Rows.Add(null, "1007", "عصير مانجو 250 مل", "مشروبات", "حبة", 180.0, 250.0, 80, 20, soon);
                prods.Rows.Add(null, "1008", "مسحوق غسيل 3 كيلو", "منظفات", "عبوة", 2100.0, 2600.0, 4, 8, "");
                prods.Rows.Add(null, "1009", "شاي أحمر 100 كيس", "مواد غذائية", "علبة", 900.0, 1200.0, 25, 5, nextYear);
                prods.Rows.Add(null, "1010", "بسكويت شوكولاتة", "حلويات", "حبة", 120.0, 200.0, 60, 15, nextYear);
            }

            var custs = Db.Tables["Customers"]!;
            if (custs.Rows.Count == 0)
            {
                custs.Rows.Add(null, "أحمد محمد الصالح", "771234567", "الحي الشمالي");
                custs.Rows.Add(null, "خالد علي عبدالله", "775554433", "الشارع التجاري");
            }

            var sups = Db.Tables["Suppliers"]!;
            if (sups.Rows.Count == 0)
            {
                sups.Rows.Add(null, "مندوب شركة الخير للأغذية", "770112233", "مجموعة الخير التجارية");
                sups.Rows.Add(null, "موزع الألبان والمشروبات", "773445566", "شركة المراعي السعيدة");
            }

            Save();
        }

        public static string GetSetting(string key, string defaultVal = "")
        {
            var t = Db.Tables["Settings"];
            if (t == null) return defaultVal;
            var row = t.AsEnumerable().FirstOrDefault(r => r["Key"]?.ToString() == key);
            return row?["Value"]?.ToString() ?? defaultVal;
        }

        public static void SetSetting(string key, string value, bool saveNow = true)
        {
            var t = Db.Tables["Settings"]!;
            var row = t.AsEnumerable().FirstOrDefault(r => r["Key"]?.ToString() == key);
            if (row == null) t.Rows.Add(key, value);
            else row["Value"] = value;
            if (saveNow) Save();
        }

        public static string NextInvoiceNo()
        {
            var sales = Db.Tables["Sales"]!;
            int maxId = sales.Rows.Count == 0 ? 0 : sales.AsEnumerable().Max(r => Convert.ToInt32(r["Id"]));
            return $"INV-{(maxId + 1):D5}";
        }

        public static double GetCustomerBalance(int customerId)
        {
            var ledger = Db.Tables["CustomerLedger"]!;
            double debt = 0, paid = 0;
            foreach (DataRow r in ledger.Rows)
            {
                if (Convert.ToInt32(r["CustomerId"]) != customerId) continue;
                double amt = Convert.ToDouble(r["Amount"]);
                if (r["TransactionType"]?.ToString() == "دين") debt += amt;
                else paid += amt;
            }
            return debt - paid;
        }

        public static double GetTotalAllDebts()
        {
            var custs = Db.Tables["Customers"]!;
            double total = 0;
            foreach (DataRow c in custs.Rows)
            {
                double b = GetCustomerBalance(Convert.ToInt32(c["Id"]));
                if (b > 0) total += b;
            }
            return total;
        }

        public static void BackupDatabase(string destinationPath)
        {
            LoadAllTablesFromSql();
            Db.WriteXml(destinationPath, XmlWriteMode.WriteSchema);
        }

        public static void RestoreDatabase(string sourcePath)
        {
            MessageBox.Show("لاستعادة نسخة SQL Server، استخدم خيار Restore Database من داخل SSMS لضمان سلامة الجداول والتريجرز.", "معلومة");
        }

        public static void OpenDataFolder()
        {
            if (!Directory.Exists(DataFolder)) Directory.CreateDirectory(DataFolder);
            Process.Start(new ProcessStartInfo("explorer.exe", DataFolder) { UseShellExecute = true });
        }

        public static void PrintTextDocument(string docTitle, string content)
        {
            string[] lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            int currentLine = 0;

            PrintDocument pd = new PrintDocument { DocumentName = docTitle };
            pd.PrintPage += (s, e) =>
            {
                if (e.Graphics == null) return;
                using Font font = new Font("Tahoma", 11);
                float y = e.MarginBounds.Top;
                float lineHeight = font.GetHeight(e.Graphics) + 5;
                StringFormat sf = new StringFormat(StringFormatFlags.DirectionRightToLeft);

                while (currentLine < lines.Length)
                {
                    if (y + lineHeight > e.MarginBounds.Bottom)
                    {
                        e.HasMorePages = true;
                        return;
                    }
                    e.Graphics.DrawString(lines[currentLine], font, Brushes.Black,
                        new RectangleF(e.MarginBounds.Left, y, e.MarginBounds.Width, lineHeight), sf);
                    y += lineHeight;
                    currentLine++;
                }
                e.HasMorePages = false;
                currentLine = 0;
            };

            using PrintPreviewDialog preview = new PrintPreviewDialog
            {
                Document = pd,
                Width = 850,
                Height = 650,
                StartPosition = FormStartPosition.CenterScreen,
                Text = "معاينة الطباعة / حفظ PDF"
            };
            preview.ShowDialog();
        }
    }
}