using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace GrocerySystem
{
    public class AuditLogForm : Form
    {
        private ComboBox cmbActionFilter = new ComboBox();
        private TextBox txtSearch = new TextBox();
        private DataGridView dgvLog = new DataGridView();
        private Label lblCount = new Label();
        private DataTable currentData = new DataTable();

        public AuditLogForm()
        {
            this.BackColor = UiTheme.BgLight;
            this.RightToLeft = RightToLeft.Yes;
            this.Font = UiTheme.MainFont;

            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            FlowLayoutPanel topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(10, 12, 10, 8),
                Margin = new Padding(0, 0, 0, 8)
            };

            Label lFilter = new Label { Text = "نوع العملية:", AutoSize = true, Font = UiTheme.BoldFont, Padding = new Padding(6, 7, 2, 0) };
            cmbActionFilter = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbActionFilter.Items.AddRange(new object[] { "جميع العمليات", "إضافة صنف", "تعديل صنف", "حذف صنف" });
            cmbActionFilter.SelectedIndex = 0;
            cmbActionFilter.SelectedIndexChanged += (s, e) => ApplyFilter();

            Label lSearch = new Label { Text = "🔍 بحث بالتفاصيل:", AutoSize = true, Font = UiTheme.BoldFont, Padding = new Padding(10, 7, 2, 0) };
            txtSearch = new TextBox { Width = 220 };
            txtSearch.TextChanged += (s, e) => ApplyFilter();

            Button btnRefresh = UiTheme.MakeButton("🔄 تحديث", UiTheme.Primary, 105, 34);
            btnRefresh.Click += (s, e) => LoadAuditFromSql();

            Button btnExport = UiTheme.MakeButton("📊 تصدير Excel", UiTheme.Success, 130, 34);
            btnExport.Click += BtnExport_Click;

            lblCount = new Label { AutoSize = true, Font = UiTheme.BoldFont, ForeColor = UiTheme.Purple, Padding = new Padding(12, 7, 4, 0) };

            topBar.Controls.AddRange(new Control[] { lFilter, cmbActionFilter, lSearch, txtSearch, btnRefresh, btnExport, lblCount });

            dgvLog.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(dgvLog);

            root.Controls.Add(topBar, 0, 0);
            root.Controls.Add(dgvLog, 0, 1);
            this.Controls.Add(root);

            LoadAuditFromSql();
        }

        private void LoadAuditFromSql()
        {
            try
            {
                using var con = new SqlConnection(DatabaseHelper.ConnectionString);
                con.Open();
                string sql = @"
                    SELECT TOP 500
                        LogId AS [رقم السجل],
                        ActionType AS [نوع العملية],
                        TableName AS [الجدول],
                        Details AS [التفاصيل],
                        CONVERT(NVARCHAR(19), ActionDate, 120) AS [التاريخ والوقت]
                    FROM AuditLog
                    ORDER BY ActionDate DESC, LogId DESC";

                using var da = new SqlDataAdapter(sql, con);
                currentData = new DataTable();
                da.Fill(currentData);
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"تعذر قراءة سجل المراقبة (AuditLog) من SQL Server:\n{ex.Message}", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ApplyFilter()
        {
            if (currentData.Columns.Count == 0) return;

            string action = cmbActionFilter.SelectedItem?.ToString() ?? "جميع العمليات";
            string q = txtSearch.Text.Trim().ToLower();

            DataTable filtered = currentData.Clone();
            foreach (DataRow r in currentData.Rows)
            {
                string rowAction = r["نوع العملية"]?.ToString() ?? "";
                string details = r["التفاصيل"]?.ToString() ?? "";

                if (action != "جميع العمليات" && rowAction != action) continue;
                if (!string.IsNullOrEmpty(q) && !details.ToLower().Contains(q) && !rowAction.ToLower().Contains(q)) continue;

                filtered.ImportRow(r);
            }

            dgvLog.DataSource = filtered;
            lblCount.Text = $"السجلات: {filtered.Rows.Count}";

            foreach (DataGridViewRow row in dgvLog.Rows)
            {
                string act = row.Cells["نوع العملية"].Value?.ToString() ?? "";
                if (act.Contains("حذف")) row.DefaultCellStyle.BackColor = Color.MistyRose;
                else if (act.Contains("إضافة")) row.DefaultCellStyle.BackColor = Color.FromArgb(236, 253, 245);
            }
        }

        private void BtnExport_Click(object? sender, EventArgs e)
        {
            if (dgvLog.Rows.Count == 0)
            {
                MessageBox.Show("لا توجد بيانات للتصدير.", "تنبيه");
                return;
            }

            using SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "Excel CSV|*.csv",
                FileName = $"AuditLog_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            StringBuilder sb = new StringBuilder();
            for (int c = 0; c < dgvLog.Columns.Count; c++)
            {
                if (c > 0) sb.Append(',');
                sb.Append('"').Append(dgvLog.Columns[c].HeaderText.Replace("\"", "\"\"")).Append('"');
            }
            sb.AppendLine();

            foreach (DataGridViewRow row in dgvLog.Rows)
            {
                for (int c = 0; c < dgvLog.Columns.Count; c++)
                {
                    if (c > 0) sb.Append(',');
                    string val = row.Cells[c].Value?.ToString() ?? "";
                    sb.Append('"').Append(val.Replace("\"", "\"\"")).Append('"');
                }
                sb.AppendLine();
            }

            File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show("تم تصدير سجل المراقبة إلى Excel (CSV) بنجاح!", "نجاح");
        }
    }
}