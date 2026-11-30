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
    public partial class Others : Form
    {
        public Others()
        {
            InitializeComponent();
            Nav.WireStaffSidebar(this, guna2Button2, guna2Button4, guna2Button5, guna2Button1);
            Nav.ApplyUserBadge(label1, label2);
            Nav.WireStaffProfile(this);
            Nav.WireOrderType(guna2Button15, guna2Button14);

            CartPanel cart = CartPanel.Attach(guna2Panel4);
            Nav.WireShortcuts(this, cart);

            Load += (s, e) =>
            {
                try
                {
                    Action refresh = MenuBinder.Bind(this, false);
                    cart.OrderPlaced += (s2, e2) => refresh();   // stock changed after an order
                    Ui.AutoRefresh(this, 15, refresh);           // prices / stock changed by someone else
                }
                catch (Exception ex)
                {
                    Ui.ShowError("Could not load the menu.", ex);
                }
            };
        }

        // The handlers below are referenced by Others.Designer.cs (and may be used by the designer),
        // so they stay even though they are empty.
        private void menuStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {

        }

        private void samyang_Click(object sender, EventArgs e)
        {

        }

        private void Beverages_Click(object sender, EventArgs e)
        {

        }

        private void addOns_Click(object sender, EventArgs e)
        {

        }

        private void guna2Button4_Click(object sender, EventArgs e)
        {

        }

        private void guna2Button4_Click_1(object sender, EventArgs e)
        {

        }

        private void guna2Button3_Click(object sender, EventArgs e)
        {

        }

        private void guna2Button5_Click(object sender, EventArgs e)
        {

        }

        private void guna2Button2_Click(object sender, EventArgs e)
        {

        }

        private void guna2Panel3_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
