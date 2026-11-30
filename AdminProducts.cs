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
    public partial class AdminProducts : Form
    {
        public AdminProducts()
        {
            InitializeComponent();
            Nav.WireAdminSidebar(this, guna2Button2, guna2Button3, guna2Button4, guna2Button5, guna2Button6, guna2Button7, guna2Button8, guna2Button1);
            Nav.ApplyUserBadge(label1, label2);

            Ui.PrepareGrid(dataGridView1);
            Ui.SetupSearch(guna2TextBox1, guna2ImageButton1,
                "Search by Product Code, Name, or Category", LoadProducts);
            Ui.AttachRowActions(dataGridView1, EditProduct, DeleteProduct);
            Ui.AddRowAction(dataGridView1, "Restock", RestockProduct);
            Ui.AddRowAction(dataGridView1, "Record wastage", WastageProduct);
            Ui.OnClick(AddProduct, btnAddProduct, pictureBox2);   // the icon sits on top of the button

            Load += (s, e) => LoadProducts("");
        }

        private void Reload()
        {
            LoadProducts(guna2TextBox1.Text.Trim());
        }

        private void LoadProducts(string search)
        {
            try
            {
                Ui.Fill(dataGridView1, Repo.Products(search), r => new object[]
                {
                    r["ProductCode"], Ui.ProductName(r["Name"], r["SizeOrVariant"]),
                    r["CategoryName"], r["SupplierName"],
                    Ui.Peso(Convert.ToDecimal(r["UnitPrice"])), r["Status"]
                }, "ProductID");
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not load products.", ex);
            }
        }

        private void AddProduct()
        {
            try { if (Dialogs.Product(this, null)) Reload(); }
            catch (Exception ex) { Ui.ShowError("Could not add the product.", ex); }
        }

        private void EditProduct(int id)
        {
            try { if (Dialogs.Product(this, id)) Reload(); }
            catch (Exception ex) { Ui.ShowError("Could not edit the product.", ex); }
        }

        private void WastageProduct(int id)
        {
            try { if (Dialogs.Wastage(this, id)) Reload(); }
            catch (InvalidOperationException ex) { Ui.Warn(ex.Message); }
            catch (Exception ex) { Ui.ShowError("Could not record the wastage.", ex); }
        }

        private void RestockProduct(int id)
        {
            try { if (Dialogs.Restock(this, id)) Reload(); }
            catch (Exception ex) { Ui.ShowError("Could not restock the product.", ex); }
        }

        private void DeleteProduct(int id)
        {
            try
            {
                if (!Ui.Confirm("Delete this product?", "Delete product")) return;

                try
                {
                    Repo.DeleteProduct(id);
                }
                catch (SqlException ex) when (ex.Number == 547)
                {
                    // already sold: keep the history, just take it off the menu
                    if (Ui.Confirm("This product appears in past orders, so it can't be deleted.\r\n\r\n" +
                                   "Mark it as Discontinued instead? (It stays in reports but can't be ordered.)",
                                   "Product has sales"))
                        Repo.SetProductStatus(id, "Discontinued");
                }
                Reload();
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not delete the product.", ex);
            }
        }
    }
}
