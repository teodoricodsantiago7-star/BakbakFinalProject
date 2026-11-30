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
            Nav.WireStaffProfile(this);
            Nav.WireOrderType(guna2Button15, guna2Button14);

            BuildHistory();

            CartPanel cart = CartPanel.Attach(guna2Panel4);
            Nav.WireShortcuts(this, cart);
            cart.OrderPlaced += (s, e) => LoadOrders();

            Load += (s, e) => LoadOrders();
        }

        // ----- today's orders (top) and the items of the selected order (bottom) -----

        private void BuildHistory()
        {
            var layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 5;
            layout.Padding = new Padding(8);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));     // title
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 58));      // today's orders
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));     // buttons
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));     // title
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 42));      // items
            panel1.Controls.Add(layout);

            _ordersTitle = MakeTitle("Today's Orders");
            layout.Controls.Add(_ordersTitle, 0, 0);

            _orders = MakeGrid("Order #", "Time", "Type", "Cashier", "Items", "Total", "Payment", "Status");
            _orders.SelectionChanged += (s, e) => ShowLines();
            Ui.AttachRowActions(_orders, ShowReceipt, VoidOrder, "View / Print Receipt", "Void Order");
            layout.Controls.Add(_orders, 0, 1);

            // visible buttons (the right-click menu does the same)
            var bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.FlowDirection = FlowDirection.LeftToRight;
            bar.Margin = new Padding(0);
            bar.Controls.Add(MakeBarButton("View / Print Receipt", Color.FromArgb(255, 255, 128), () => RunOnSelected(ShowReceipt)));
            bar.Controls.Add(MakeBarButton("Refund Item", Color.White, () => RunOnSelected(RefundItem)));
            bar.Controls.Add(MakeBarButton("Void Order", Color.White, () => RunOnSelected(VoidOrder)));
            layout.Controls.Add(bar, 0, 2);

            layout.Controls.Add(MakeTitle("Items in the selected order"), 0, 3);

            _lines = MakeGrid("Item", "Qty", "Price", "Subtotal");
            layout.Controls.Add(_lines, 0, 4);
        }

        private static Button MakeBarButton(string text, Color back, Action click)
        {
            var b = new Button();
            b.Text = text;
            b.Size = new Size(150, 34);
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = back;
            b.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.Margin = new Padding(0, 4, 8, 0);
            b.Click += (s, e) => click();
            return b;
        }

        private void RunOnSelected(Action<int> action)
        {
            int? id = Ui.SelectedId(_orders);
            if (!id.HasValue) { Ui.Info("Select an order in the list first."); return; }
            action(id.Value);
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
                    Ui.Peso(Convert.ToDecimal(r["TotalAmount"])),
                    r["PaymentMethod"], r["Status"]
                }, "OrderID");

                decimal sum = 0;
                int count = 0;
                for (int i = 0; i < orders.Rows.Count; i++)
                {
                    bool voided = Convert.ToString(orders.Rows[i]["Status"]) == "Voided";
                    if (voided)
                    {
                        _orders.Rows[i].DefaultCellStyle.ForeColor = Color.Gray;
                        _orders.Rows[i].DefaultCellStyle.Font = new Font(_orders.Font, FontStyle.Strikeout);
                    }
                    else
                    {
                        sum += Convert.ToDecimal(orders.Rows[i]["TotalAmount"]);
                        count++;
                    }
                }
                _ordersTitle.Text = "Today's Orders  -  " + count + " order(s), " + Ui.Peso(sum);

                ShowLines();
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not load today's orders.", ex);
            }
        }

        private void ShowReceipt(int orderId)
        {
            Receipt.Show(this, orderId);
        }

        private void RefundItem(int orderId)
        {
            RefundChoice choice = Dialogs.Refund(this, orderId);
            if (choice == null) return;
            try
            {
                decimal amount = Repo.RefundItem(orderId, choice.ProductId, choice.Qty, choice.Reason, Session.UserId);
                LoadOrders();
                Ui.Info("Refunded " + Ui.Peso(amount) + ".\r\nGive the customer that amount. The items are back in stock.");
            }
            catch (InvalidOperationException ex)
            {
                Ui.Warn(ex.Message);
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not refund the item.", ex);
            }
        }

        private void VoidOrder(int orderId)
        {
            string reason = Dialogs.VoidReason(this, orderId);
            if (reason == null) return;
            if (!Ui.Confirm("Void order #" + orderId + " (" + reason + ")?\r\n\nThis can't be undone.", "Void Order")) return;
            try
            {
                Repo.VoidOrder(orderId, Session.UserId, reason);
                LoadOrders();
                Ui.Info("Order #" + orderId + " was voided and its stock restored.");
            }
            catch (InvalidOperationException ex)
            {
                Ui.Warn(ex.Message);
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not void the order.", ex);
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
