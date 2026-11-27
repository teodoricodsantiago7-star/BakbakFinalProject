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
    public partial class Admin : Form
    {
        public Admin()
        {
            InitializeComponent();
            Nav.WireAdminSidebar(this, guna2Button2, guna2Button3, guna2Button4, guna2Button5, guna2Button6, guna2Button7, guna2Button8, guna2Button1);
            Nav.ApplyUserBadge(label1, label2);

            Ui.PrepareGrid(dataGridView1);   // Recent Products
            Ui.PrepareGrid(dataGridView2);   // Low Stocks Alert
            Ui.PrepareGrid(dataGridView3);   // Expiry Date Reminder

            Load += (s, e) => LoadDashboard();
        }

        private void LoadDashboard()
        {
            try
            {
                // Stat cards
                label30.Text = Db.Count("SELECT COUNT(*) FROM Products").ToString();      // Total Products
                label5.Text  = Db.Count("SELECT COUNT(*) FROM vw_LowStockAlerts").ToString(); // Low Stocks
                label7.Text  = Db.Count("SELECT COUNT(*) FROM Suppliers").ToString();     // Suppliers
                label9.Text  = Db.Count("SELECT COUNT(*) FROM Categories").ToString();    // Categories

                Ui.Fill(dataGridView1, Repo.RecentProducts(15), r => new object[]
                {
                    r["ProductCode"], Ui.ProductName(r["Name"], r["SizeOrVariant"]),
                    r["CategoryName"], r["SupplierName"],
                    Ui.Peso(Convert.ToDecimal(r["UnitPrice"])), r["Status"]
                }, "ProductID");

                Ui.Fill(dataGridView2, Repo.LowStock(), r => new object[]
                {
                    r["ProductCode"], Ui.ProductName(r["Name"], r["SizeOrVariant"]), r["CurrentStock"]
                }, "ProductID");

                Ui.Fill(dataGridView3, Repo.ExpiringSoon(), r => new object[]
                {
                    r["ProductCode"], Ui.ProductName(r["Name"], r["SizeOrVariant"]),
                    Convert.ToDateTime(r["ExpirationDate"]).ToString("MMM dd, yyyy")
                }, "ProductID");
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not load the dashboard.", ex);
            }
        }
    }
}
