using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BakbakUI
{
    public partial class AdminReports : Form
    {
        private static readonly string[] ReportTypes =
        {
            "List of Products", "Low Stock", "Expiring Soon (30 days)", "Sales by Day", "Sales by Product", "Stock Movements", "Activity Log"
        };

        // index 0 = "All"; the rest line up with the combo box items
        private readonly List<int?> _categoryIds = new List<int?>();
        private readonly List<int?> _supplierIds = new List<int?>();

        public AdminReports()
        {
            InitializeComponent();
            Nav.WireAdminSidebar(this, guna2Button2, guna2Button3, guna2Button4, guna2Button5, guna2Button6, guna2Button7, guna2Button8, guna2Button1);
            Nav.ApplyUserBadge(label1, label2);

            Ui.PrepareGrid(dataGridView1);
            guna2Button10.Text = "Export CSV";   // was a leftover "ADMIN" button
            guna2Button9.Click += (s, e) => Generate();
            guna2Button10.Click += (s, e) => ExportCsv();
            AddPrintButton();
            guna2ComboBox1.SelectedIndexChanged += (s, e) => UpdateFilterState();

            Load += (s, e) =>
            {
                LoadFilters();
                Generate();
            };
        }

        // "Print" sits next to Export CSV; built in code so the designer stays untouched
        private void AddPrintButton()
        {
            var print = new Guna.UI2.WinForms.Guna2Button();
            print.Text = "Print / PDF";
            print.Size = guna2Button10.Size;
            print.Location = new Point(guna2Button9.Right + (guna2Button9.Left - guna2Button10.Left - guna2Button10.Width), guna2Button10.Top);
            print.BorderRadius = guna2Button10.BorderRadius;
            print.BorderThickness = guna2Button10.BorderThickness;
            print.BorderColor = guna2Button10.BorderColor;
            print.FillColor = Color.White;
            print.ForeColor = Color.Black;
            print.Font = guna2Button10.Font;
            print.Cursor = Cursors.Hand;
            print.Click += (s, e) =>
            {
                string name = guna2ComboBox1.SelectedIndex >= 0 ? ReportTypes[guna2ComboBox1.SelectedIndex] : ReportTypes[0];
                ReportPrinter.Print(this, name, dataGridView1);
            };
            guna2Button10.Parent.Controls.Add(print);
            print.BringToFront();
        }

        private void LoadFilters()
        {
            try
            {
                guna2ComboBox1.Items.Clear();
                foreach (string t in ReportTypes) guna2ComboBox1.Items.Add(t);
                guna2ComboBox1.SelectedIndex = 0;

                FillFilter(guna2ComboBox2, _categoryIds, Repo.Categories(""), "CategoryID", "CategoryName");
                FillFilter(guna2ComboBox3, _supplierIds, Repo.Suppliers(""), "SupplierID", "Name");
                UpdateFilterState();
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not load the report filters.", ex);
            }
        }

        private static void FillFilter(ComboBox box, List<int?> ids, DataTable table, string idColumn, string nameColumn)
        {
            box.Items.Clear();
            ids.Clear();
            box.Items.Add("All");
            ids.Add(null);
            foreach (DataRow r in table.Rows)
            {
                box.Items.Add(Convert.ToString(r[nameColumn]));
                ids.Add(Convert.ToInt32(r[idColumn]));
            }
            box.SelectedIndex = 0;
        }

        // "Sales by Day" has nothing to filter by category or supplier
        private void UpdateFilterState()
        {
            int kind = guna2ComboBox1.SelectedIndex;
            bool filters = kind != 3 && kind != 6;   // Sales by Day and Activity Log have no category / supplier
            guna2ComboBox2.Enabled = filters;
            guna2ComboBox3.Enabled = filters;
        }

        private static int? PickedId(ComboBox box, List<int?> ids)
        {
            int i = box.SelectedIndex;
            return (i >= 0 && i < ids.Count) ? ids[i] : null;
        }

        private void Generate()
        {
            try
            {
                int? cat = PickedId(guna2ComboBox2, _categoryIds);
                int? sup = PickedId(guna2ComboBox3, _supplierIds);

                DataTable table;
                switch (guna2ComboBox1.SelectedIndex)
                {
                    case 1: table = Repo.ReportLowStock(cat, sup); break;
                    case 2: table = Repo.ReportExpiring(cat, sup); break;
                    case 3: table = Repo.ReportSalesByDay(); break;
                    case 4: table = Repo.ReportSalesByProduct(cat, sup); break;
                    case 5: table = Repo.ReportStockLog(cat, sup); break;
                    case 6: table = Repo.ReportActivity(); break;
                    default: table = Repo.ReportProducts(cat, sup); break;
                }

                ShowTable(table);

                string name = guna2ComboBox1.SelectedIndex >= 0 ? ReportTypes[guna2ComboBox1.SelectedIndex] : ReportTypes[0];
                label10.Text = name + "  (" + table.Rows.Count + " row" + (table.Rows.Count == 1 ? "" : "s") + ")";
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not generate the report.", ex);
            }
        }

        private void ShowTable(DataTable table)
        {
            DataGridView g = dataGridView1;
            g.Rows.Clear();
            g.Columns.Clear();
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            foreach (DataColumn c in table.Columns)
            {
                var col = new DataGridViewTextBoxColumn();
                col.HeaderText = c.ColumnName;
                col.Name = "col" + c.Ordinal;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
                g.Columns.Add(col);
            }

            foreach (DataRow row in table.Rows)
            {
                var cells = new object[table.Columns.Count];
                for (int i = 0; i < cells.Length; i++)
                    cells[i] = Format(table.Columns[i].ColumnName, row[i]);
                g.Rows.Add(cells);
            }
        }

        private static string Format(string column, object value)
        {
            if (value == null || value == DBNull.Value) return "";
            if (value is DateTime)
                return ((DateTime)value).ToString(column == "When" ? "MMM dd, yyyy hh:mm tt" : "MMM dd, yyyy");
            if (value is decimal && (column == "Unit Price" || column == "Revenue")) return Ui.Peso((decimal)value);
            return Convert.ToString(value);
        }

        private void ExportCsv()
        {
            if (dataGridView1.Rows.Count == 0)
            {
                Ui.Info("There is nothing to export. Generate a report first.");
                return;
            }

            try
            {
                using (var dialog = new SaveFileDialog())
                {
                    dialog.Filter = "CSV file (*.csv)|*.csv";
                    dialog.FileName = "report-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv";
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;

                    var sb = new StringBuilder();
                    sb.AppendLine(string.Join(",", dataGridView1.Columns.Cast<DataGridViewColumn>()
                        .Select(c => Csv(c.HeaderText))));
                    foreach (DataGridViewRow row in dataGridView1.Rows)
                        sb.AppendLine(string.Join(",", row.Cells.Cast<DataGridViewCell>()
                            .Select(c => Csv(Convert.ToString(c.Value)))));

                    File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(true));
                    Ui.Info("Report saved to:\r\n" + dialog.FileName);
                }
            }
            catch (Exception ex)
            {
                Ui.Warn("Could not save the file.\r\n\r\n" + ex.Message);
            }
        }

        private static string Csv(string text)
        {
            text = text ?? "";
            return text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0
                ? "\"" + text.Replace("\"", "\"\"") + "\""
                : text;
        }
    }
}
