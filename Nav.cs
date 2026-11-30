using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace BakbakUI
{
    /// <summary>
    /// Handles moving between forms, sidebar wiring, logout, and the user badge.
    /// The app runs on an ApplicationContext so any form can be the "main" form
    /// and the app only exits when the current one is closed.
    /// </summary>
    internal static class Nav
    {
        private static ApplicationContext _context;

        public static ApplicationContext CreateContext(Form first)
        {
            _context = new ApplicationContext(first);
            return _context;
        }

        /// <summary>Open <paramref name="next"/> in the same spot and close <paramref name="current"/>.</summary>
        public static void GoTo(Form current, Form next)
        {
            next.StartPosition = FormStartPosition.Manual;
            next.Location = current.Location;
            next.WindowState = current.WindowState;

            _context.MainForm = next;   // switch first so closing 'current' doesn't exit the app
            next.Show();
            current.Close();
        }

        public static void Logout(Form current)
        {
            bool pending = Cart.Count > 0 || HeldOrders.Count > 0;
            string question = pending
                ? (Cart.Count > 0 ? "This order has " + Cart.Count + " item(s) that haven't been placed yet.\r\n" : "") +
                  (HeldOrders.Count > 0 ? HeldOrders.Count + " held order(s) are waiting.\r\n" : "") +
                  "\r\nIf you log out now they will be discarded. Log out anyway?"
                : "Are you sure you want to log out?";
            var answer = MessageBox.Show(question, "Logout",
                MessageBoxButtons.YesNo, pending ? MessageBoxIcon.Warning : MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            Repo.Log("Logout", Session.Username);
            Session.Clear();
            GoTo(current, new Login());
        }

        /// <summary>Signs out without asking (inactivity). Closes any open popup first.</summary>
        public static void ForceLogout(string reason)
        {
            Form main = _context == null ? null : _context.MainForm;
            if (main == null || main is Login) return;

            Repo.Log("Logout", Session.Username + " (" + reason + ")");
            Session.Clear();

            foreach (Form f in new System.Collections.Generic.List<Form>(Application.OpenForms.Cast<Form>()))
                if (f != main && f.Modal) f.Close();     // payment / receipt / price popups

            GoTo(main, new Login());
            MessageBox.Show("You were logged out because of " + reason + ".", "BakBak",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>Re-opens the same screen so it shows fresh data.</summary>
        public static void Reload(Form current)
        {
            GoTo(current, (Form)Activator.CreateInstance(current.GetType()));
        }

        // Sidebar wiring

        public static void WireAdminSidebar(Form owner,
            Control dashboard, Control products, Control categories, Control suppliers,
            Control reports, Control users, Control settings, Control logout)
        {
            Link<Admin>(dashboard, owner);
            Link<AdminProducts>(products, owner);
            Link<AdminCategories>(categories, owner);
            Link<AdminSuppliers>(suppliers, owner);
            Link<AdminReports>(reports, owner);
            Link<AdminUsers>(users, owner);
            Link<AdminSettings>(settings, owner);

            logout.Cursor = Cursors.Hand;
            logout.Click += (s, e) => Logout(owner);
        }

        public static void WireStaffSidebar(Form owner,
            Control chickens, Control others, Control orders, Control logout)
        {
            Link<Chickens>(chickens, owner);
            Link<Others>(others, owner);
            Link<Orders>(orders, owner);

            logout.Cursor = Cursors.Hand;
            logout.Click += (s, e) => Logout(owner);
        }

        private static void Link<T>(Control button, Form owner) where T : Form, new()
        {
            button.Cursor = Cursors.Hand;
            button.Click += (s, e) =>
            {
                if (owner is T) return;          // already on this page
                GoTo(owner, new T());
            };
        }

        // Header badge ("Admin : Admin 01" / "Staff : Cashier 01")

        public static void ApplyUserBadge(Label roleLabel, Label nameLabel)
        {
            if (Session.Role == UserRole.None) return;   // e.g. opened straight from the designer

            roleLabel.Text = Session.Role == UserRole.Admin ? "Admin :" : "Staff :";
            nameLabel.Text = Session.DisplayName;

            // click the badge for the account menu
            var menu = new ContextMenuStrip();
            menu.Items.Add("Change my password...", null, (s, e) => DataTools.ChangeMyPassword(roleLabel.FindForm()));
            if (Session.Role == UserRole.Admin)
            {
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("Import products from CSV...", null, (s, e) => DataTools.ImportProducts(roleLabel.FindForm()));
                menu.Items.Add("End-of-day close...", null, (s, e) => DataTools.EndOfDay(roleLabel.FindForm()));
                menu.Items.Add("Create new recovery key...", null, (s, e) => DataTools.NewRecoveryKey(roleLabel.FindForm()));
                menu.Items.Add("Back up database...", null, (s, e) => DataTools.Backup(roleLabel.FindForm()));
                menu.Items.Add("Restore database...", null, (s, e) => DataTools.Restore(roleLabel.FindForm()));
            }

            var tip = new ToolTip();
            foreach (Label l in new[] { roleLabel, nameLabel })
            {
                l.Cursor = Cursors.Hand;
                tip.SetToolTip(l, "Click for account options");
                l.Click += (s, e) => menu.Show(Cursor.Position);
            }
        }

        // Keyboard shortcuts on the staff screens: F2 place order, F3 hold, F4 recall, + / - quantity, Delete remove
        public static void WireShortcuts(Form form, CartPanel cart)
        {
            form.KeyPreview = true;
            form.KeyDown += (s, e) =>
            {
                if (form.ActiveControl is TextBoxBase) return;   // typing in a search box
                bool inCart = cart.ContainsFocus;                 // + - Delete only act while the cart has focus
                bool handled = true;
                switch (e.KeyCode)
                {
                    case Keys.F2: cart.PlaceOrderNow(); break;
                    case Keys.F3: cart.HoldNow(); break;
                    case Keys.F4: cart.RecallNow(); break;
                    case Keys.Add:
                    case Keys.Oemplus: if (inCart) cart.ChangeNow(+1); else handled = false; break;
                    case Keys.Subtract:
                    case Keys.OemMinus: if (inCart) cart.ChangeNow(-1); else handled = false; break;
                    case Keys.Delete: if (inCart) cart.RemoveNow(); else handled = false; break;
                    default: handled = false; break;
                }
                if (handled) { e.Handled = true; e.SuppressKeyPress = true; }
            };
        }

        // Staff profile button + name label (lblStaffName, btnStaffProfile in the staff screens)

        public static void WireStaffProfile(Form form)
        {
            Control name = form.Controls.Find("lblStaffName", true).FirstOrDefault();
            Control button = form.Controls.Find("btnStaffProfile", true).FirstOrDefault();

            if (name != null && Session.Role != UserRole.None) name.Text = Session.DisplayName;
            if (button == null) return;

            button.Cursor = Cursors.Hand;
            new ToolTip().SetToolTip(button, "My profile");
            button.Click += (s, e) => DataTools.StaffProfile(form);
            if (name != null)
            {
                name.Cursor = Cursors.Hand;
                name.Click += (s, e) => DataTools.StaffProfile(form);
            }
        }

        // Dine-in / Take-out toggle

        public static void WireOrderType(Guna2Button dineIn, Guna2Button takeOut)
        {
            var selected = Color.FromArgb(255, 255, 128);

            Action refresh = () =>
            {
                dineIn.FillColor = Session.CurrentOrderType == OrderType.DineIn ? selected : Color.White;
                takeOut.FillColor = Session.CurrentOrderType == OrderType.TakeOut ? selected : Color.White;
            };

            dineIn.Click += (s, e) => { Session.CurrentOrderType = OrderType.DineIn; refresh(); };
            takeOut.Click += (s, e) => { Session.CurrentOrderType = OrderType.TakeOut; refresh(); };

            refresh();
        }
    }
}
