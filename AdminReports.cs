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
            "List of Products", "Low Stock", "Expiring Soon (30 days)", "Sales by Day", "Sales by Product", "Stock Movements", "Activity Log",
            "Sales by Cashier", "Day Closings", "Wastage", "Reorder List"
        };

        // date range + cashier filters, built in code next to the buttons
        private DateTimePicker _from, _to;
        private ComboBox _cashier;
        private readonly List<int?> _cashierIds = new List<int?>();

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
            AddDateFilters();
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

        private void AddDateFilters()
        {
            Control host = guna2Button10.Parent;
            int y = guna2Button10.Top + 7;
            int x = guna2Button9.Right + 120 + guna2Button10.Width + 20;   // after the Print button

            Func<string, int, Label> label = (text, left) =>
            {
                var l = new Label();
                l.Text = text;
                l.AutoSize = true;
                l.BackColor = Color.Transparent;
                l.Location = new Point(left, y + 3);
                host.Controls.Add(l);
                return l;
            };
            Func<int, DateTimePicker> picker = left =>
            {
                var d = new DateTimePicker();
                d.Format = DateTimePickerFormat.Short;
                d.ShowCheckBox = true;     // unchecked = no limit
                d.Checked = false;
                d.Width = 112;
                d.Location = new Point(left, y);
                host.Controls.Add(d);
                return d;
            };

            label("From", x);
            _from = picker(x + 38);
            label("To", x + 164);
            _to = picker(x + 188);
            label("Cashier", x + 312);
            _cashier = new ComboBox();
            _cashier.DropDownStyle = ComboBoxStyle.DropDownList;
            _cashier.Width = 150;
            _cashier.Location = new Point(x + 366, y);
            host.Controls.Add(_cashier);

            foreach (Control c in new Control[] { _from, _to, _cashier }) c.BringToFront();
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
                _cashier.Items.Clear();
                _cashierIds.Clear();
                _cashier.Items.Add("All cashiers");
                _cashierIds.Add(null);
                foreach (DataRow r in Repo.UserNames().Rows)
                {
                    _cashier.Items.Add(Convert.ToString(r["FullName"]));
                    _cashierIds.Add(Convert.ToInt32(r["UserID"]));
                }
                _cashier.SelectedIndex = 0;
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
            // category / supplier: product-based reports only
            bool products = kind == 0 || kind == 1 || kind == 2 || kind == 4 || kind == 5 || kind == 9 || kind == 10;
            guna2ComboBox2.Enabled = products;
            guna2ComboBox3.Enabled = products;

            // date range: everything that happens over time
            bool dated = kind == 3 || kind == 4 || kind == 5 || kind == 6 || kind == 7 || kind == 8 || kind == 9;
            if (_from != null) { _from.Enabled = dated; _to.Enabled = dated; }

            // cashier: sales by day / by product
            if (_cashier != null) _cashier.Enabled = kind == 3 || kind == 4;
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

                DateTime? from = _from.Enabled && _from.Checked ? (DateTime?)_from.Value.Date : null;
                DateTime? to = _to.Enabled && _to.Checked ? (DateTime?)_to.Value.Date : null;
                if (from.HasValue && to.HasValue && from.Value > to.Value)
                {
                    Ui.Warn("The From date is after the To date.");
                    return;
                }
                int? user = _cashier.Enabled && _cashier.SelectedIndex > 0 ? _cashierIds[_cashier.SelectedIndex] : null;

                DataTable table;
                switch (guna2ComboBox1.SelectedIndex)
                {
                    case 1: table = Repo.ReportLowStock(cat, sup); break;
                    case 2: table = Repo.ReportExpiring(cat, sup); break;
                    case 3: table = Repo.ReportSalesByDay(from, to, user); break;
                    case 4: table = Repo.ReportSalesByProduct(cat, sup, from, to, user); break;
                    case 5: table = Repo.ReportStockLog(cat, sup, from, to); break;
                    case 6: table = Repo.ReportActivity(from, to); break;
                    case 7: table = Repo.ReportSalesByCashier(from, to); break;
                    case 8: table = Repo.ReportDayClose(from, to); break;
                    case 9: table = Repo.ReportWastage(cat, sup, from, to); break;
                    case 10: table = Repo.ReportReorder(cat, sup); break;
                    default: table = Repo.ReportProducts(cat, sup); break;
                }

                ShowTable(table);

                string name = guna2ComboBox1.SelectedIndex >= 0 ? ReportTypes[guna2ComboBox1.SelectedIndex] : ReportTypes[0];
                string range = "";
                if (from.HasValue || to.HasValue)
                    range = "  [" + (from.HasValue ? from.Value.ToString("MMM dd, yyyy") : "start") + " to " +
                            (to.HasValue ? to.Value.ToString("MMM dd, yyyy") : "today") + "]";
                label10.Text = name + range + "  (" + table.Rows.Count + " row" + (table.Rows.Count == 1 ? "" : "s") + ")";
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
            if (value is decimal && (column == "Unit Price" || column == "Revenue" || column == "Discounts" ||
                                     column == "Refunded" || column == "Value" || column == "Opening Float" ||
                                     column == "Cash Sales" || column == "Expected" || column == "Counted" ||
                                     column == "Over / Short"))
                return Ui.Peso((decimal)value);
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
