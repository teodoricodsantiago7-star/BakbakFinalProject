using System;
using System.Drawing;
using System.Windows.Forms;

namespace BakbakUI
{
    public partial class Login : Form
    {
        private static readonly Color SelectedColor = Color.FromArgb(255, 255, 128);

        private UserRole _selectedRole = UserRole.Admin;

        public Login()
        {
            InitializeComponent();

            // Real placeholders instead of pre-filled text the user has to delete
            guna2TextBox1.DefaultText = "";
            guna2TextBox1.Text = "";
            guna2TextBox1.PlaceholderText = "Username";
            guna2TextBox2.DefaultText = "";
            guna2TextBox2.Text = "";
            guna2TextBox2.PlaceholderText = "Password";
            guna2TextBox2.UseSystemPasswordChar = true;
            Ui.AddPasswordToggle(guna2TextBox2);   // eye icon: show / hide password

            guna2Button3.Text = "Sign In";

            guna2Button1.Click += (s, e) => SelectRole(UserRole.Admin);   // ADMIN
            guna2Button2.Click += (s, e) => SelectRole(UserRole.Staff);   // STAFF
            guna2Button3.Click += (s, e) => SignIn();                     // Sign In

            guna2TextBox1.KeyDown += EnterKeySignsIn;
            guna2TextBox2.KeyDown += EnterKeySignsIn;

            SelectRole(UserRole.Admin);
        }

        private void SelectRole(UserRole role)
        {
            _selectedRole = role;
            guna2Button1.FillColor = role == UserRole.Admin ? SelectedColor : Color.White;
            guna2Button2.FillColor = role == UserRole.Staff ? SelectedColor : Color.White;
        }

        private void EnterKeySignsIn(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            SignIn();
        }

        private void SignIn()
        {
            string username = guna2TextBox1.Text.Trim();
            string password = guna2TextBox2.Text;

            if (username.Length == 0 || password.Length == 0)
            {
                MessageBox.Show("Please enter your username and password.", "Login",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int userId = 0;
            string fullName = "";
            bool ok;

            try
            {
                ok = Auth.TryLogin(_selectedRole, username, password, out userId, out fullName);
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not reach the database. Check the connection string in App.config.", ex);
                return;
            }

            if (!ok)
            {
                MessageBox.Show("Invalid username, password, or role.", "Login failed",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                guna2TextBox2.Clear();
                guna2TextBox2.Focus();
                return;
            }

            Session.SignIn(userId, _selectedRole, username, fullName);

            if (_selectedRole == UserRole.Admin)
                Nav.GoTo(this, new Admin());
            else
                Nav.GoTo(this, new Chickens());
        }
    }
}
