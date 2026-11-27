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
    public partial class AdminCategories : Form
    {
        public AdminCategories()
        {
            InitializeComponent();
            Nav.WireAdminSidebar(this, guna2Button2, guna2Button3, guna2Button4, guna2Button5, guna2Button6, guna2Button7, guna2Button8, guna2Button1);
            Nav.ApplyUserBadge(label1, label2);

            Ui.PrepareGrid(dataGridView1);
            Ui.SetupSearch(guna2TextBox1, guna2ImageButton1,
                "Search by Category Code or Name", LoadCategories);
            Ui.AttachRowActions(dataGridView1, EditCategory, DeleteCategory);
            Ui.OnClick(AddCategory, btnAddCategory, pictureBox2);   // the icon sits on top of the button

            Load += (s, e) => LoadCategories("");
        }

        private void Reload()
        {
            LoadCategories(guna2TextBox1.Text.Trim());
        }

        private void LoadCategories(string search)
        {
            try
            {
                Ui.Fill(dataGridView1, Repo.Categories(search), r => new object[]
                {
                    r["CategoryCode"], r["CategoryName"]
                }, "CategoryID");
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not load categories.", ex);
            }
        }

        private void AddCategory()
        {
            try { if (Dialogs.Category(this, null)) Reload(); }
            catch (Exception ex) { Ui.ShowError("Could not add the category.", ex); }
        }

        private void EditCategory(int id)
        {
            try { if (Dialogs.Category(this, id)) Reload(); }
            catch (Exception ex) { Ui.ShowError("Could not edit the category.", ex); }
        }

        private void DeleteCategory(int id)
        {
            try
            {
                int products = Repo.ProductCountInCategory(id);
                string question = products > 0
                    ? "This category has " + products + " product(s). Deleting it also deletes those products " +
                      "(it is refused if any of them were already sold).\r\n\r\nDelete the category?"
                    : "Delete this category?";
                if (!Ui.Confirm(question, "Delete category")) return;

                Repo.DeleteCategory(id);
                Reload();
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not delete the category.", ex);
            }
        }
    }
}
