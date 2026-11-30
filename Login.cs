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
            AddForgotLink();

            Shown += (s, e) => DataTools.CheckSchema(this);   // warns if AddFeatures.sql was not run
        }

        // "Forgot password?" under the Sign In button (built in code, no designer change)
        private void AddForgotLink()
        {
            var link = new LinkLabel();
            link.Text = "Forgot password?";
            link.AutoSize = true;
            link.BackColor = Color.Transparent;
            link.Cursor = Cursors.Hand;
            link.Location = new Point(guna2Button3.Left, guna2Button3.Bottom + 10);
            link.LinkClicked += (s, e) => DataTools.ForgotPassword(this);
            guna2Button3.Parent.Controls.Add(link);
            link.BringToFront();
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
            int minutesLeft = 0;
            LoginResult result;

            try
            {
                result = Auth.TryLogin(_selectedRole, username, password, out userId, out fullName, out minutesLeft);
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not reach the database. Check the connection string in App.config.", ex);
                return;
            }

            if (result == LoginResult.Locked)
            {
                MessageBox.Show("Too many wrong passwords. This account is locked for about " + minutesLeft +
                    " more minute(s). Please try again later or ask an admin.", "Account locked",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                guna2TextBox2.Clear();
                return;
            }

            if (result != LoginResult.Ok)
            {
                MessageBox.Show("Invalid username, password, or role.", "Login failed",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                guna2TextBox2.Clear();
                guna2TextBox2.Focus();
                return;
            }

            Session.SignIn(userId, _selectedRole, username, fullName);
            Repo.Log(userId, "Login", username + " (" + _selectedRole + ")");

            if (_selectedRole == UserRole.Admin)
            {
                DataTools.EnsureRecoveryKey(this);   // first admin sign-in: shows the recovery key once
                DataTools.ShowAdminAlerts(this);     // low stock / expiring / sales so far
                DataTools.AutoBackup();              // once a day, in the background
                Nav.GoTo(this, new Admin());
            }
            else
                Nav.GoTo(this, new Chickens());
        }
    }
}
