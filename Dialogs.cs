using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace BakbakUI
{
    /// <summary>
    /// A small "label + field" form built in code, used for every Add / Edit popup.
    /// Set <see cref="Saver"/>; return true from it when the data was saved.
    /// </summary>
    internal sealed class FieldDialog : Form
    {
        private int _y = 20;

        public Func<bool> Saver;

        public FieldDialog(string title)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.Cornsilk;
            Font = new Font("Segoe UI", 9.5F);
            ClientSize = new Size(460, 120);
        }

        private T Row<T>(string label, T control) where T : Control
        {
            var lbl = new Label();
            lbl.Text = label;
            lbl.AutoSize = false;
            lbl.Location = new Point(20, _y + 4);
            lbl.Size = new Size(130, 24);
            lbl.TextAlign = ContentAlignment.MiddleLeft;

            control.Location = new Point(160, _y);
            control.Width = 270;

            Controls.Add(lbl);
            Controls.Add(control);
            _y += 38;
            return control;
        }

        public TextBox AddText(string label, string value, int maxLength, bool password = false)
        {
            var tb = new TextBox();
            tb.Text = value ?? "";
            tb.MaxLength = maxLength;
            if (password) tb.UseSystemPasswordChar = true;
            Row(label, tb);

            if (password)
            {
                // eye button: click to show or hide what was typed
                tb.Width = 236;
                var eye = new Button();
                eye.Size = new Size(30, tb.Height + 2);
                eye.Location = new Point(tb.Right + 4, tb.Top - 1);
                eye.FlatStyle = FlatStyle.Flat;
                eye.BackColor = Color.White;
                eye.Cursor = Cursors.Hand;
                eye.TabStop = false;
                eye.Image = Ui.EyeIcon(false);
                eye.ImageAlign = ContentAlignment.MiddleCenter;
                eye.Click += (s, e) =>
                {
                    tb.UseSystemPasswordChar = !tb.UseSystemPasswordChar;
                    eye.Image = Ui.EyeIcon(!tb.UseSystemPasswordChar);
                };
                Controls.Add(eye);
            }
            return tb;
        }

        public ComboBox AddCombo(string label, IEnumerable<string> items, string selected)
        {
            var cb = new ComboBox();
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (string item in items) cb.Items.Add(item);
            int index = cb.Items.IndexOf(selected ?? "");
            cb.SelectedIndex = index >= 0 ? index : (cb.Items.Count > 0 ? 0 : -1);
            return Row(label, cb);
        }

        /// <summary>Drop-down filled from a table (shows displayMember, returns valueMember).</summary>
        public ComboBox AddLookup(string label, DataTable table, string valueMember, string displayMember, object selected)
        {
            var cb = new ComboBox();
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.DataSource = table;
            cb.ValueMember = valueMember;
            cb.DisplayMember = displayMember;
            if (selected != null) cb.SelectedValue = selected;
            return Row(label, cb);
        }

        public NumericUpDown AddNumber(string label, decimal value, int decimals, decimal max)
        {
            var n = new NumericUpDown();
            n.DecimalPlaces = decimals;
            n.Minimum = 0;
            n.Maximum = max;
            n.ThousandsSeparator = true;
            n.Value = Math.Min(Math.Max(value, 0), max);
            return Row(label, n);
        }

        /// <summary>Date with a tick box: unticked means "no date".</summary>
        public DateTimePicker AddOptionalDate(string label, DateTime? value)
        {
            var d = new DateTimePicker();
            d.Format = DateTimePickerFormat.Short;
            d.ShowCheckBox = true;
            d.Value = value.HasValue ? value.Value : DateTime.Today;
            d.Checked = value.HasValue;
            return Row(label, d);
        }

        public void AddNote(string text)
        {
            var note = new Label();
            note.Text = text;
            note.AutoSize = false;
            note.ForeColor = Color.DimGray;
            note.Location = new Point(20, _y);
            note.Size = new Size(410, 36);
            Controls.Add(note);
            _y += 40;
        }

        public bool Run(IWin32Window owner)
        {
            _y += 6;

            var ok = new Button();
            ok.Text = "Save";
            ok.Size = new Size(100, 32);
            ok.Location = new Point(240, _y);
            ok.FlatStyle = FlatStyle.Flat;
            ok.BackColor = Color.FromArgb(255, 255, 128);
            ok.Click += (s, e) =>
            {
                try
                {
                    if (Saver == null || Saver())
                        DialogResult = DialogResult.OK;
                }
                catch (Exception ex)
                {
                    Ui.Warn(Ui.DbMessage(ex));
                }
            };

            var cancel = new Button();
            cancel.Text = "Cancel";
            cancel.Size = new Size(100, 32);
            cancel.Location = new Point(350, _y);
            cancel.FlatStyle = FlatStyle.Flat;
            cancel.BackColor = Color.White;
            cancel.DialogResult = DialogResult.Cancel;

            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
            ClientSize = new Size(460, _y + 52);

            bool saved = ShowDialog(owner) == DialogResult.OK;
            Dispose();
            return saved;
        }
    }

    /// <summary>One method per popup. Each returns true when something was saved.</summary>
    internal static class Dialogs
    {
        private static string Str(DataRow row, string column)
        {
            if (row == null || row[column] == DBNull.Value) return "";
            return Convert.ToString(row[column]);
        }

        private static bool Need(TextBox box, string label)
        {
            if (box.Text.Trim().Length > 0) return true;
            Ui.Warn(label + " is required.");
            box.Focus();
            return false;
        }

        // ---------- categories ----------

        public static bool Category(IWin32Window owner, int? id)
        {
            DataRow row = id.HasValue ? Repo.Category(id.Value) : null;
            var dlg = new FieldDialog(id.HasValue ? "Edit Category" : "Add Category");

            string code = row != null ? Str(row, "CategoryCode") : Repo.NextCode("Categories", "CategoryCode", "CAT-", 3);
            TextBox tbCode = dlg.AddText("Category Code", code, 20);
            TextBox tbName = dlg.AddText("Category Name", Str(row, "CategoryName"), 50);

            dlg.Saver = () =>
            {
                if (!Need(tbCode, "Category Code") || !Need(tbName, "Category Name")) return false;
                Repo.SaveCategory(id, tbCode.Text.Trim(), tbName.Text.Trim());
                return true;
            };
            return dlg.Run(owner);
        }

        // ---------- suppliers ----------

        public static bool Supplier(IWin32Window owner, int? id)
        {
            DataRow row = id.HasValue ? Repo.Supplier(id.Value) : null;
            var dlg = new FieldDialog(id.HasValue ? "Edit Supplier" : "Add Supplier");

            string code = row != null ? Str(row, "SupplierCode") : Repo.NextCode("Suppliers", "SupplierCode", "SUP-", 2);
            TextBox tbCode = dlg.AddText("Supplier Code", code, 20);
            TextBox tbName = dlg.AddText("Name", Str(row, "Name"), 100);
            TextBox tbContact = dlg.AddText("Contact Person", Str(row, "ContactPerson"), 100);
            TextBox tbNumber = dlg.AddText("Contact Number", Str(row, "ContactNumber"), 30);
            TextBox tbCity = dlg.AddText("City", Str(row, "City"), 50);

            dlg.Saver = () =>
            {
                if (!Need(tbCode, "Supplier Code") || !Need(tbName, "Supplier Name")) return false;
                Repo.SaveSupplier(id, tbCode.Text.Trim(), tbName.Text.Trim(),
                    NullIfEmpty(tbContact.Text), NullIfEmpty(tbNumber.Text), NullIfEmpty(tbCity.Text));
                return true;
            };
            return dlg.Run(owner);
        }

        private static string NullIfEmpty(string s)
        {
            s = (s ?? "").Trim();
            return s.Length == 0 ? null : s;
        }

        // ---------- products ----------

        public static bool Product(IWin32Window owner, int? id)
        {
            DataTable cats = Repo.Categories("");
            DataTable sups = Repo.Suppliers("");
            if (cats.Rows.Count == 0) { Ui.Warn("Add a category first."); return false; }
            if (sups.Rows.Count == 0) { Ui.Warn("Add a supplier first."); return false; }

            DataRow row = id.HasValue ? Repo.Product(id.Value) : null;
            var dlg = new FieldDialog(id.HasValue ? "Edit Product" : "Add Product");

            string code = row != null ? Str(row, "ProductCode") : Repo.NextCode("Products", "ProductCode", "PRD-", 3);
            TextBox tbCode = dlg.AddText("Product Code", code, 30);
            TextBox tbName = dlg.AddText("Name", Str(row, "Name"), 100);
            TextBox tbVariant = dlg.AddText("Size / Variant", Str(row, "SizeOrVariant"), 30);
            ComboBox cbCat = dlg.AddLookup("Category", cats, "CategoryID", "CategoryName",
                row != null ? (object)Convert.ToInt32(row["CategoryID"]) : null);
            ComboBox cbSup = dlg.AddLookup("Supplier", sups, "SupplierID", "Name",
                row != null ? (object)Convert.ToInt32(row["SupplierID"]) : null);
            NumericUpDown nPrice = dlg.AddNumber("Unit Price (₱)", row != null ? Convert.ToDecimal(row["UnitPrice"]) : 0, 2, 9999999m);
            NumericUpDown nStock = dlg.AddNumber("Current Stock", row != null ? Convert.ToInt32(row["CurrentStock"]) : 0, 0, 1000000m);
            NumericUpDown nMin = dlg.AddNumber("Minimum Stock", row != null ? Convert.ToInt32(row["MinimumStockThreshold"]) : 10, 0, 1000000m);
            DateTime? exp = (row != null && row["ExpirationDate"] != DBNull.Value)
                ? (DateTime?)Convert.ToDateTime(row["ExpirationDate"]) : null;
            DateTimePicker dtExp = dlg.AddOptionalDate("Expiration Date", exp);
            ComboBox cbStatus = dlg.AddCombo("Status", new[] { "Available", "Out of Stock", "Discontinued" },
                row != null ? Str(row, "Status") : "Available");

            dlg.Saver = () =>
            {
                if (!Need(tbCode, "Product Code") || !Need(tbName, "Name")) return false;

                int stock = (int)nStock.Value;
                string status = Convert.ToString(cbStatus.SelectedItem);
                // keep Status and Stock from contradicting each other
                if (status == "Available" && stock == 0) status = "Out of Stock";
                else if (status == "Out of Stock" && stock > 0) status = "Available";

                Repo.SaveProduct(id, tbCode.Text.Trim(), tbName.Text.Trim(), NullIfEmpty(tbVariant.Text),
                    Convert.ToInt32(cbCat.SelectedValue), Convert.ToInt32(cbSup.SelectedValue),
                    nPrice.Value, stock, (int)nMin.Value,
                    dtExp.Checked ? (DateTime?)dtExp.Value.Date : null, status);
                return true;
            };
            return dlg.Run(owner);
        }

        // ---------- users ----------

        public static bool User(IWin32Window owner, int? id)
        {
            DataRow row = id.HasValue ? Repo.User(id.Value) : null;
            bool isSelf = id.HasValue && id.Value == Session.UserId;
            var dlg = new FieldDialog(id.HasValue ? "Edit User" : "Add User");

            TextBox tbFull = dlg.AddText("Full Name", Str(row, "FullName"), 100);
            TextBox tbUser = dlg.AddText("Username", Str(row, "Username"), 50);
            TextBox tbPw = dlg.AddText(id.HasValue ? "New Password" : "Password", "", 100, true);
            TextBox tbPw2 = dlg.AddText("Confirm Password", "", 100, true);
            ComboBox cbRole = dlg.AddCombo("Role", new[] { "Admin", "Staff" }, row != null ? Str(row, "Role") : "Staff");
            ComboBox cbStatus = dlg.AddCombo("Status", new[] { "Active", "Inactive" }, row != null ? Str(row, "Status") : "Active");
            if (id.HasValue) dlg.AddNote("Leave the password boxes empty to keep the current password.");

            dlg.Saver = () =>
            {
                if (!Need(tbFull, "Full Name") || !Need(tbUser, "Username")) return false;

                string role = Convert.ToString(cbRole.SelectedItem);
                string status = Convert.ToString(cbStatus.SelectedItem);

                string hash = null;
                if (!id.HasValue || tbPw.Text.Length > 0)
                {
                    if (tbPw.Text.Length < 6)
                    {
                        Ui.Warn("The password must be at least 6 characters.");
                        tbPw.Focus();
                        return false;
                    }
                    if (tbPw.Text != tbPw2.Text)
                    {
                        Ui.Warn("The two passwords don't match.");
                        tbPw2.Focus();
                        return false;
                    }
                    hash = PasswordHasher.Hash(tbPw.Text);
                }

                if (id.HasValue)
                {
                    bool wasActiveAdmin = Str(row, "Role") == "Admin" && Str(row, "Status") == "Active";
                    bool staysActiveAdmin = role == "Admin" && status == "Active";
                    if (wasActiveAdmin && !staysActiveAdmin)
                    {
                        if (isSelf)
                        {
                            Ui.Warn("You can't remove admin access from, or deactivate, the account you are logged in with.");
                            return false;
                        }
                        if (Repo.ActiveAdminCount(id.Value) == 0)
                        {
                            Ui.Warn("This is the last active admin. Make another user an active admin first.");
                            return false;
                        }
                    }
                }

                Repo.SaveUser(id, tbFull.Text.Trim(), tbUser.Text.Trim(), hash, role, status);
                return true;
            };
            return dlg.Run(owner);
        }

        // ---------- price (Settings) ----------

        /// <summary>Returns the new price, or null if the person cancelled.</summary>
        public static decimal? Price(IWin32Window owner, string productName, decimal current)
        {
            var dlg = new FieldDialog("Change Price");
            dlg.AddNote(productName + "\r\nCurrent price: " + Ui.PriceTag(current));
            NumericUpDown n = dlg.AddNumber("New Price (₱)", current, 2, 9999999m);

            decimal chosen = current;
            dlg.Saver = () => { chosen = n.Value; return true; };
            return dlg.Run(owner) ? (decimal?)chosen : null;
        }
    }
}
