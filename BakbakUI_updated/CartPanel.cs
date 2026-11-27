using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace BakbakUI
{
    /// <summary>
    /// The "current order" box shown on the right side of the staff screens
    /// (Chickens, Others, Orders). Built in code so no designer changes are needed.
    /// </summary>
    internal sealed class CartPanel : Panel
    {
        private static readonly Color Yellow = Color.FromArgb(255, 255, 128);

        private readonly DataGridView _grid = new DataGridView();
        private readonly Label _total = new Label();

        /// <summary>Raised after an order was saved (the Orders screen refreshes its list).</summary>
        public event EventHandler OrderPlaced;

        /// <summary>Puts the cart under the Dine-in / Take-out buttons of <paramref name="host"/>.</summary>
        public static CartPanel Attach(Control host)
        {
            var panel = new CartPanel();
            panel.Location = new Point(10, 76);
            panel.Size = new Size(host.Width - 20, host.Height - 86);
            panel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            host.Controls.Add(panel);
            panel.Reload();
            return panel;
        }

        private CartPanel()
        {
            BackColor = Color.Black;

            var layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 5;
            layout.BackColor = Color.Black;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            Controls.Add(layout);

            var title = new Label();
            title.Text = "Current Order";
            title.ForeColor = Yellow;
            title.Font = new Font("Bahnschrift SemiCondensed", 14F, FontStyle.Bold);
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(title, 0, 0);

            BuildGrid();
            layout.Controls.Add(_grid, 0, 1);

            var buttons = new TableLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.ColumnCount = 5;
            buttons.RowCount = 1;
            buttons.Margin = new Padding(0);
            for (int i = 0; i < 5; i++) buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

            Button minus = MakeButton("-", Color.White);
            Button plus = MakeButton("+", Color.White);
            Button note = MakeButton("Note", Color.White);
            Button remove = MakeButton("Remove", Color.White);
            Button clear = MakeButton("Clear", Color.White);
            foreach (Button b in new[] { note, remove, clear }) b.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            minus.Click += (s, e) => ChangeSelected(-1);
            plus.Click += (s, e) => ChangeSelected(+1);
            note.Click += (s, e) => NoteSelected();
            remove.Click += (s, e) => RemoveSelected();
            clear.Click += (s, e) => ClearAll();
            buttons.Controls.Add(minus, 0, 0);
            buttons.Controls.Add(plus, 1, 0);
            buttons.Controls.Add(note, 2, 0);
            buttons.Controls.Add(remove, 3, 0);
            buttons.Controls.Add(clear, 4, 0);
            layout.Controls.Add(buttons, 0, 2);

            _total.ForeColor = Color.White;
            _total.Font = new Font("Bahnschrift SemiCondensed", 16F, FontStyle.Bold);
            _total.Dock = DockStyle.Fill;
            _total.TextAlign = ContentAlignment.MiddleRight;
            layout.Controls.Add(_total, 0, 3);

            Button place = MakeButton("Place Order", Yellow);
            place.Font = new Font("Bahnschrift SemiCondensed", 14F, FontStyle.Bold);
            place.Click += (s, e) => PlaceOrder();
            layout.Controls.Add(place, 0, 4);

            Cart.Changed += OnCartChanged;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Cart.Changed -= OnCartChanged;
            base.Dispose(disposing);
        }

        private void OnCartChanged(object sender, EventArgs e)
        {
            Reload();
        }

        private static Button MakeButton(string text, Color back)
        {
            var b = new Button();
            b.Text = text;
            b.Dock = DockStyle.Fill;
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = back;
            b.ForeColor = Color.Black;
            b.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.Margin = new Padding(2);
            return b;
        }

        private void BuildGrid()
        {
            _grid.Dock = DockStyle.Fill;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.ReadOnly = true;
            _grid.MultiSelect = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.BackgroundColor = Color.Black;
            _grid.BorderStyle = BorderStyle.None;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(60, 60, 60);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            _grid.DefaultCellStyle.BackColor = Color.FromArgb(35, 35, 35);
            _grid.DefaultCellStyle.ForeColor = Color.White;
            _grid.DefaultCellStyle.SelectionBackColor = Yellow;
            _grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            _grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;

            _grid.Columns.Add(MakeColumn("Item", 46));
            _grid.Columns.Add(MakeColumn("Qty", 12));
            _grid.Columns.Add(MakeColumn("Price", 20));
            _grid.Columns.Add(MakeColumn("Total", 22));
            _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        }

        private static DataGridViewTextBoxColumn MakeColumn(string header, float weight)
        {
            var c = new DataGridViewTextBoxColumn();
            c.HeaderText = header;
            c.FillWeight = weight;
            c.SortMode = DataGridViewColumnSortMode.NotSortable;
            return c;
        }

        private void Reload()
        {
            int keepProduct = SelectedProductId() ?? -1;

            _grid.Rows.Clear();
            foreach (CartLine l in Cart.Lines)
            {
                string shown = l.Note.Length == 0 ? l.Display : l.Display + "\r\n» " + l.Note;
                int i = _grid.Rows.Add(shown, l.Quantity, Ui.Peso(l.Price), Ui.Peso(l.Total));
                _grid.Rows[i].Tag = l.ProductId;
                if (l.ProductId == keepProduct) _grid.CurrentCell = _grid.Rows[i].Cells[0];
            }

            string type = Session.CurrentOrderType == OrderType.DineIn ? "Dine-in" : "Take-out";
            _total.Text = Cart.Count + " item(s)   Total: " + Ui.Peso(Cart.Total);
        }

        private int? SelectedProductId()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Tag == null) return null;
            return Convert.ToInt32(_grid.CurrentRow.Tag);
        }

        private void ChangeSelected(int delta)
        {
            int? id = SelectedProductId();
            if (!id.HasValue) { Ui.Info("Select an item in the order first."); return; }
            string msg;
            if (!Cart.TryChange(id.Value, delta, out msg) && msg != null) Ui.Warn(msg);
        }

        private void NoteSelected()
        {
            int? id = SelectedProductId();
            if (!id.HasValue) { Ui.Info("Select an item in the order first."); return; }

            CartLine line = null;
            foreach (CartLine l in Cart.Lines) if (l.ProductId == id.Value) line = l;
            if (line == null) return;

            var dlg = new FieldDialog("Item Note");
            dlg.AddNote(line.Display + "\r\nFor example: no sauce, extra rice, sauce on the side.");
            TextBox tb = dlg.AddText("Note", line.Note, 100);
            dlg.Saver = () => { Cart.SetNote(id.Value, tb.Text); return true; };
            dlg.Run(FindForm());
        }

        private void RemoveSelected()
        {
            int? id = SelectedProductId();
            if (!id.HasValue) { Ui.Info("Select an item in the order first."); return; }
            Cart.Remove(id.Value);
        }

        private void ClearAll()
        {
            if (Cart.Lines.Count == 0) return;
            if (Ui.Confirm("Remove every item from this order?")) Cart.Clear();
        }

        private void PlaceOrder()
        {
            if (Cart.Lines.Count == 0)
            {
                Ui.Info("The order is empty. Tap an item on the menu to add it.");
                return;
            }

            string type = Session.CurrentOrderType == OrderType.DineIn ? "Dine-in" : "Take-out";

            PaymentInfo pay = Dialogs.Payment(FindForm(), Cart.Total, type, Cart.Count);
            if (pay == null) return;

            int savedOrderId;
            try
            {
                decimal total;
                int orderId = Repo.PlaceOrder(Session.UserId, type, new List<CartLine>(Cart.Lines), pay, out total);
                savedOrderId = orderId;
                Cart.Clear();
            }
            catch (InvalidOperationException ex)
            {
                // sold out / unavailable: nothing was saved
                Ui.Warn(ex.Message + "\r\n\r\nNothing was saved. Adjust the order and try again.");
                return;
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not save the order.", ex);
                return;
            }

            // the order is saved; anything below must not look like a failed save
            try { Receipt.Show(FindForm(), savedOrderId); }
            catch (Exception ex) { Ui.Warn("The order was saved (#" + savedOrderId + ") but the receipt could not be shown.\r\n\r\n" + ex.Message); }

            try
            {
                EventHandler handler = OrderPlaced;
                if (handler != null) handler(this, EventArgs.Empty);
            }
            catch (Exception) { }
        }
    }
}
