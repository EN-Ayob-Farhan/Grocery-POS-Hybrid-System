using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace GrocerySystem
{
    public static class CsvExporter
    {
        public static void ExportGrid(DataGridView dgv, string baseFileName)
        {
            if (dgv.Rows.Count == 0)
            {
                MessageBox.Show("لا توجد بيانات للتصدير في الجدول الحالي.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "Excel CSV File|*.csv",
                FileName = $"{baseFileName}_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (sfd.ShowDialog() != DialogResult.OK) return;

            StringBuilder sb = new StringBuilder();
            bool firstCol = true;
            foreach (DataGridViewColumn col in dgv.Columns)
            {
                if (!col.Visible) continue;
                if (!firstCol) sb.Append(',');
                sb.Append('"').Append(col.HeaderText.Replace("\"", "\"\"")).Append('"');
                firstCol = false;
            }
            sb.AppendLine();

            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.IsNewRow) continue;
                firstCol = true;
                foreach (DataGridViewColumn col in dgv.Columns)
                {
                    if (!col.Visible) continue;
                    if (!firstCol) sb.Append(',');
                    string val = row.Cells[col.Index].Value?.ToString() ?? "";
                    sb.Append('"').Append(val.Replace("\"", "\"\"")).Append('"');
                    firstCol = false;
                }
                sb.AppendLine();
            }

            File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show($"تم تصدير البيانات إلى ملف Excel (CSV) بنجاح!\n\nالمسار:\n{sfd.FileName}", "نجاح التصدير", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}