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
    public partial class AdminSettings : Form
    {
        public AdminSettings()
        {
            InitializeComponent();
            Nav.WireAdminSidebar(this, guna2Button2, guna2Button3, guna2Button4, guna2Button5, guna2Button6, guna2Button7, guna2Button8, guna2Button1);
            Nav.ApplyUserBadge(label1, label2);
        }

        // Prices: click a price (or its button) to change it. The change is saved to Products.UnitPrice,
        // so the Chickens and Others screens show it the next time they open.
        private void AdminSettings_Load(object sender, EventArgs e)
        {
            try
            {
                MenuBinder.Bind(this, true);

                var note = new Label();
                note.Text = "Click a price or its button to change it.";
                note.AutoSize = true;
                note.ForeColor = Color.DimGray;
                note.Font = new Font("Segoe UI", 10F, FontStyle.Italic);
                note.BackColor = Color.Transparent;
                note.Location = new Point(label3.Right + 24, label3.Top + 10);
                label3.Parent.Controls.Add(note);
                note.BringToFront();
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not load the menu prices.", ex);
            }
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }
    }
}
