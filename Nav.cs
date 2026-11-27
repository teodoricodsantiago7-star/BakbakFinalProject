using System;
using System.Drawing;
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
            var answer = MessageBox.Show("Are you sure you want to log out?", "Logout",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            Session.Clear();
            GoTo(current, new Login());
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
