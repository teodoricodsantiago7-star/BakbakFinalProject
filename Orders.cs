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
    public partial class Orders : Form
    {
        private DataGridView _orders;
        private DataGridView _lines;
        private Label _ordersTitle;

        public Orders()
        {
            InitializeComponent();
            Nav.WireStaffSidebar(this, guna2Button2, guna2Button4, guna2Button5, guna2Button1);
            Nav.ApplyUserBadge(label1, label2);
            Nav.WireOrderType(guna2Button15, guna2Button14);

            BuildHistory();

            CartPanel cart = CartPanel.Attach(guna2Panel4);
            cart.OrderPlaced += (s, e) => LoadOrders();

            Load += (s, e) => LoadOrders();
        }

        // ----- today's orders (top) and the items of the selected order (bottom) -----

        private void BuildHistory()
        {
            var layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 4;
            layout.Padding = new Padding(8);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
            panel1.Controls.Add(layout);

            _ordersTitle = MakeTitle("Today's Orders");
            layout.Controls.Add(_ordersTitle, 0, 0);

            _orders = MakeGrid("Order #", "Time", "Type", "Cashier", "Items", "Total");
            _orders.SelectionChanged += (s, e) => ShowLines();
            layout.Controls.Add(_orders, 0, 1);

            layout.Controls.Add(MakeTitle("Items in the selected order"), 0, 2);

            _lines = MakeGrid("Item", "Qty", "Price", "Subtotal");
            layout.Controls.Add(_lines, 0, 3);
        }

        private static Label MakeTitle(string text)
        {
            var l = new Label();
            l.Text = text;
            l.Dock = DockStyle.Fill;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Font = new Font("Bahnschrift SemiCondensed", 13F, FontStyle.Bold);
            return l;
        }

        private static DataGridView MakeGrid(params string[] headers)
        {
            var g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.MultiSelect = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 255, 128);
            g.DefaultCellStyle.SelectionForeColor = Color.Black;
            foreach (string h in headers)
            {
                var c = new DataGridViewTextBoxColumn();
                c.HeaderText = h;
                c.SortMode = DataGridViewColumnSortMode.NotSortable;
                g.Columns.Add(c);
            }
            return g;
        }

        private void LoadOrders()
        {
            try
            {
                DataTable orders = Repo.TodaysOrders();
                Ui.Fill(_orders, orders, r => new object[]
                {
                    r["OrderID"],
                    Convert.ToDateTime(r["OrderDate"]).ToString("hh:mm tt"),
                    r["OrderType"], r["FullName"],
                    r["Items"] == DBNull.Value ? 0 : r["Items"],
                    Ui.Peso(Convert.ToDecimal(r["TotalAmount"]))
                }, "OrderID");

                decimal sum = 0;
                foreach (DataRow r in orders.Rows) sum += Convert.ToDecimal(r["TotalAmount"]);
                _ordersTitle.Text = "Today's Orders  -  " + orders.Rows.Count + " order(s), " + Ui.Peso(sum);

                ShowLines();
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not load today's orders.", ex);
            }
        }

        private void ShowLines()
        {
            _lines.Rows.Clear();
            int? id = Ui.SelectedId(_orders);
            if (!id.HasValue) return;

            try
            {
                Ui.Fill(_lines, Repo.OrderLines(id.Value), r => new object[]
                {
                    Ui.ProductName(r["Name"], r["SizeOrVariant"]), r["Quantity"],
                    Ui.Peso(Convert.ToDecimal(r["Price"])), Ui.Peso(Convert.ToDecimal(r["Subtotal"]))
                });
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not load the order items.", ex);
            }
        }

        // Left over from the designer; kept because the designer file may reference them.
        private void guna2ImageButton10_Click(object sender, EventArgs e)
        {

        }

        private void guna2Panel4_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
