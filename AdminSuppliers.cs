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
    public partial class AdminSuppliers : Form
    {
        public AdminSuppliers()
        {
            InitializeComponent();
            Nav.WireAdminSidebar(this, guna2Button2, guna2Button3, guna2Button4, guna2Button5, guna2Button6, guna2Button7, guna2Button8, guna2Button1);
            Nav.ApplyUserBadge(label1, label2);

            Ui.PrepareGrid(dataGridView1);
            Ui.SetupSearch(guna2TextBox1, guna2ImageButton1,
                "Search by Supplier Code, Name, Contact, or City", LoadSuppliers);
            Ui.AttachRowActions(dataGridView1, EditSupplier, DeleteSupplier);
            Ui.OnClick(AddSupplier, btnAddSupplier, pictureBox2);   // the icon sits on top of the button

            Load += (s, e) => LoadSuppliers("");
        }

        private void Reload()
        {
            LoadSuppliers(guna2TextBox1.Text.Trim());
        }

        private void LoadSuppliers(string search)
        {
            try
            {
                Ui.Fill(dataGridView1, Repo.Suppliers(search), r => new object[]
                {
                    r["SupplierID"], r["SupplierCode"], r["Name"],
                    r["ContactPerson"], r["ContactNumber"], r["City"]
                }, "SupplierID");
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not load suppliers.", ex);
            }
        }

        private void AddSupplier()
        {
            try { if (Dialogs.Supplier(this, null)) Reload(); }
            catch (Exception ex) { Ui.ShowError("Could not add the supplier.", ex); }
        }

        private void EditSupplier(int id)
        {
            try { if (Dialogs.Supplier(this, id)) Reload(); }
            catch (Exception ex) { Ui.ShowError("Could not edit the supplier.", ex); }
        }

        private void DeleteSupplier(int id)
        {
            try
            {
                int products = Repo.ProductCountForSupplier(id);
                string question = products > 0
                    ? "This supplier has " + products + " product(s). Deleting it also deletes those products " +
                      "(it is refused if any of them were already sold).\r\n\r\nDelete the supplier?"
                    : "Delete this supplier?";
                if (!Ui.Confirm(question, "Delete supplier")) return;

                Repo.DeleteSupplier(id);
                Reload();
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not delete the supplier.", ex);
            }
        }
    }
}
