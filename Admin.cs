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
    public partial class Admin : Form
    {
        public Admin()
        {
            InitializeComponent();
            Nav.WireAdminSidebar(this, guna2Button2, guna2Button3, guna2Button4, guna2Button5, guna2Button6, guna2Button7, guna2Button8, guna2Button1);
            Nav.ApplyUserBadge(label1, label2);

            Ui.PrepareGrid(dataGridView1);   // Recent Products
            Ui.PrepareGrid(dataGridView2);   // Low Stocks Alert
            Ui.PrepareGrid(dataGridView3);   // Expiry Date Reminder

            Load += (s, e) =>
            {
                BuildSalesStrip();
                LoadDashboard(false);
                Ui.AutoRefresh(this, 30, () => LoadDashboard(true));   // keeps the numbers current
            };
        }

        // ----- "Today" strip at the bottom of the Recent Products panel (built in code) -----

        private Label _salesValue, _ordersValue, _bestValue;

        private void BuildSalesStrip()
        {
            Control host = dataGridView1.Parent;
            if (host == null) return;

            const int stripHeight = 56;
            dataGridView1.Height -= stripHeight + 6;

            var strip = new TableLayoutPanel();
            strip.BackColor = Color.Cornsilk;
            strip.ColumnCount = 3;
            strip.RowCount = 1;
            strip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            strip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            strip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            strip.Location = new Point(dataGridView1.Left, dataGridView1.Bottom + 6);
            strip.Size = new Size(dataGridView1.Width, stripHeight);
            strip.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

            strip.Controls.Add(MakeStat("Sales today", out _salesValue), 0, 0);
            strip.Controls.Add(MakeStat("Orders today", out _ordersValue), 1, 0);
            Control best = MakeStat("Best seller today  (click for chart)", out _bestValue);
            strip.Controls.Add(best, 2, 0);
            Action openChart = () => TopSellersForm.Show(this);
            best.Cursor = Cursors.Hand;
            best.Click += (s, e) => openChart();
            foreach (Control c in best.Controls) { c.Cursor = Cursors.Hand; c.Click += (s, e) => openChart(); }

            host.Controls.Add(strip);
            strip.BringToFront();
        }

        private static Control MakeStat(string caption, out Label value)
        {
            var box = new Panel();
            box.Dock = DockStyle.Fill;
            box.Margin = new Padding(0);

            var cap = new Label();
            cap.Text = caption;
            cap.ForeColor = Color.DimGray;
            cap.Font = new Font("Segoe UI", 8.5F);
            cap.Location = new Point(10, 4);
            cap.AutoSize = true;

            value = new Label();
            value.Text = "-";
            value.ForeColor = Color.Black;
            value.Font = new Font("Bahnschrift SemiCondensed", 14F, FontStyle.Bold);
            value.Location = new Point(10, 22);
            value.AutoSize = false;
            value.Size = new Size(260, 28);
            value.AutoEllipsis = true;

            box.Controls.Add(cap);
            box.Controls.Add(value);
            return box;
        }

        private void LoadDashboard(bool quiet)
        {
            try
            {
                if (_salesValue != null)
                {
                    DataRow t = Repo.TodaySales();
                    _salesValue.Text = Ui.Peso(Convert.ToDecimal(t["Revenue"]));
                    _ordersValue.Text = Convert.ToString(t["Orders"]);
                    DataTable best = Repo.TodayBestSellers(1);
                    _bestValue.Text = best.Rows.Count == 0
                        ? "-"
                        : Convert.ToString(best.Rows[0]["Item"]) + "  (" + Convert.ToString(best.Rows[0]["Qty"]) + " sold)";
                }

                // Stat cards
                label30.Text = Db.Count("SELECT COUNT(*) FROM Products").ToString();      // Total Products
                label5.Text  = Db.Count("SELECT COUNT(*) FROM vw_LowStockAlerts").ToString(); // Low Stocks
                label7.Text  = Db.Count("SELECT COUNT(*) FROM Suppliers").ToString();     // Suppliers
                label9.Text  = Db.Count("SELECT COUNT(*) FROM Categories").ToString();    // Categories

                Ui.Fill(dataGridView1, Repo.RecentProducts(15), r => new object[]
                {
                    r["ProductCode"], Ui.ProductName(r["Name"], r["SizeOrVariant"]),
                    r["CategoryName"], r["SupplierName"],
                    Ui.Peso(Convert.ToDecimal(r["UnitPrice"])), r["Status"]
                }, "ProductID");

                Ui.Fill(dataGridView2, Repo.LowStock(), r => new object[]
                {
                    r["ProductCode"], Ui.ProductName(r["Name"], r["SizeOrVariant"]), r["CurrentStock"]
                }, "ProductID");

                Ui.Fill(dataGridView3, Repo.ExpiringSoon(), r => new object[]
                {
                    r["ProductCode"], Ui.ProductName(r["Name"], r["SizeOrVariant"]),
                    Convert.ToDateTime(r["ExpirationDate"]).ToString("MMM dd, yyyy")
                }, "ProductID");
            }
            catch (Exception ex)
            {
                if (!quiet) Ui.ShowError("Could not load the dashboard.", ex);
            }
        }
    }
}
