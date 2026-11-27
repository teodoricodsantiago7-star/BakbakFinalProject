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
    public partial class AdminUsers : Form
    {
        public AdminUsers()
        {
            InitializeComponent();
            Nav.WireAdminSidebar(this, guna2Button2, guna2Button3, guna2Button4, guna2Button5, guna2Button6, guna2Button7, guna2Button8, guna2Button1);
            Nav.ApplyUserBadge(label1, label2);

            Ui.PrepareGrid(dataGridView1);
            Ui.SetupSearch(guna2TextBox1, guna2ImageButton1,
                "Search by Full Name, Username, or Role", LoadUsers);
            Ui.AttachRowActions(dataGridView1, EditUser, DeleteUser);
            Ui.OnClick(AddUser, btnAddUser, pictureBox2);   // the icon sits on top of the button

            Load += (s, e) => LoadUsers("");
        }

        private void Reload()
        {
            LoadUsers(guna2TextBox1.Text.Trim());
        }

        private void LoadUsers(string search)
        {
            try
            {
                // Grid columns: User ID, Full Name, Username (column is still named prodCategory), Role, Status
                Ui.Fill(dataGridView1, Repo.Users(search), r => new object[]
                {
                    r["UserID"], r["FullName"], r["Username"], r["Role"], r["Status"]
                }, "UserID");
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not load users.", ex);
            }
        }

        private void AddUser()
        {
            try { if (Dialogs.User(this, null)) Reload(); }
            catch (Exception ex) { Ui.ShowError("Could not add the user.", ex); }
        }

        private void EditUser(int id)
        {
            try { if (Dialogs.User(this, id)) Reload(); }
            catch (Exception ex) { Ui.ShowError("Could not edit the user.", ex); }
        }

        private void DeleteUser(int id)
        {
            try
            {
                if (id == Session.UserId)
                {
                    Ui.Warn("You can't delete the account you are logged in with.");
                    return;
                }

                DataRow user = Repo.User(id);
                if (user == null) { Reload(); return; }

                bool activeAdmin = Convert.ToString(user["Role"]) == "Admin" && Convert.ToString(user["Status"]) == "Active";
                if (activeAdmin && Repo.ActiveAdminCount(id) == 0)
                {
                    Ui.Warn("This is the last active admin, so it can't be deleted.");
                    return;
                }

                if (!Ui.Confirm("Delete user '" + Convert.ToString(user["Username"]) + "'?", "Delete user")) return;

                try
                {
                    Repo.DeleteUser(id);
                }
                catch (SqlException ex) when (ex.Number == 547)
                {
                    // has recorded orders: deactivate instead so sales history stays intact
                    if (Ui.Confirm("This user has recorded orders, so the account can't be deleted.\r\n\r\n" +
                                   "Set the account to Inactive instead? (They won't be able to log in.)",
                                   "User has orders"))
                        Repo.SetUserStatus(id, "Inactive");
                }
                Reload();
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not delete the user.", ex);
            }
        }
    }
}
