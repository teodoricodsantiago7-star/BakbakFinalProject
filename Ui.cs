using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace BakbakUI
{
    /// <summary>Small helpers shared by the forms.</summary>
    internal static class Ui
    {
        // ---------- formatting ----------

        /// <summary>Two decimals, used in grids, totals and reports (₱1,250.00).</summary>
        public static string Peso(decimal amount)
        {
            return "₱" + amount.ToString("N2");
        }

        /// <summary>Menu-card price: ₱70 when whole, ₱70.50 otherwise.</summary>
        public static string PriceTag(decimal amount)
        {
            return amount == Math.Floor(amount)
                ? "₱" + amount.ToString("N0")
                : "₱" + amount.ToString("N2");
        }

        /// <summary>"Original" + "2pcs" =&gt; "Original (2pcs)". Variant is optional.</summary>
        public static string ProductName(object name, object variant)
        {
            string n = Convert.ToString(name);
            string v = (variant == null || variant == DBNull.Value) ? "" : Convert.ToString(variant).Trim();
            return v.Length == 0 ? n : n + " (" + v + ")";
        }

        // ---------- message boxes ----------

        public static void Info(string text)
        {
            MessageBox.Show(text, "BakBak", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Warn(string text)
        {
            MessageBox.Show(text, "BakBak", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static bool Confirm(string text, string title = "Please confirm")
        {
            return MessageBox.Show(text, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                   == DialogResult.Yes;
        }

        /// <summary>Turns common SQL errors into something a person can act on.</summary>
        public static string DbMessage(Exception ex)
        {
            var sql = ex as SqlException;
            if (sql != null)
            {
                if (sql.Number == 2627 || sql.Number == 2601)
                    return "That code or username is already used. Please pick a different one.";
                if (sql.Number == 547)
                    return "This record is still used by other data (for example products that were already sold), so it can't be removed.";
            }
            return ex.Message;
        }

        public static void ShowError(string what, Exception ex)
        {
            MessageBox.Show(what + Environment.NewLine + Environment.NewLine + DbMessage(ex),
                "Database error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // ---------- grids ----------

        public static void PrepareGrid(DataGridView grid)
        {
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        }

        /// <summary>Fills a grid whose columns already exist (set in the designer).</summary>
        public static void Fill(DataGridView grid, DataTable table,
                                Func<DataRow, object[]> toCells, string idColumn = null)
        {
            grid.Rows.Clear();
            foreach (DataRow row in table.Rows)
            {
                int index = grid.Rows.Add(toCells(row));
                if (idColumn != null) grid.Rows[index].Tag = row[idColumn];   // for edit/delete
            }
        }

        /// <summary>ID stored in the selected row's Tag by Fill(), or null if nothing is selected.</summary>
        public static int? SelectedId(DataGridView grid)
        {
            if (grid.CurrentRow == null || grid.CurrentRow.Tag == null) return null;
            return Convert.ToInt32(grid.CurrentRow.Tag);
        }

        /// <summary>
        /// Double-click or Enter = edit, Delete key = delete, right-click menu has both.
        /// </summary>
        public static void AttachRowActions(DataGridView grid, Action<int> edit, Action<int> delete,
                                            string editText = "Edit", string deleteText = "Delete")
        {
            Action<Action<int>> run = act =>
            {
                int? id = SelectedId(grid);
                if (id.HasValue) act(id.Value);
            };

            var menu = new ContextMenuStrip();
            var miEdit = new ToolStripMenuItem(editText);
            var miDelete = new ToolStripMenuItem(deleteText);
            menu.Items.Add(miEdit);
            menu.Items.Add(miDelete);
            miEdit.Click += (s, e) => run(edit);
            miDelete.Click += (s, e) => run(delete);
            grid.ContextMenuStrip = menu;

            grid.CellMouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && e.ColumnIndex >= 0)
                {
                    grid.ClearSelection();
                    grid.CurrentCell = grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
                    grid.Rows[e.RowIndex].Selected = true;
                }
            };
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) run(edit); };
            grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete) { run(delete); e.Handled = true; }
                else if (e.KeyCode == Keys.Enter) { run(edit); e.Handled = true; }
            };

            new ToolTip().SetToolTip(grid, "Double-click = " + editText + "  |  right-click for " + editText + " / " + deleteText + "  |  Delete key = " + deleteText);
        }

        /// <summary>Adds an extra right-click item to a grid that already has AttachRowActions.</summary>
        public static void AddRowAction(DataGridView grid, string text, Action<int> action)
        {
            if (grid.ContextMenuStrip == null) grid.ContextMenuStrip = new ContextMenuStrip();
            var item = new ToolStripMenuItem(text);
            item.Click += (s, e) =>
            {
                int? id = SelectedId(grid);
                if (id.HasValue) action(id.Value);
            };
            grid.ContextMenuStrip.Items.Add(item);
        }

        /// <summary>Makes one or more controls act as a button (hand cursor + click).</summary>
        public static void OnClick(Action action, params Control[] controls)
        {
            foreach (Control c in controls)
            {
                c.Cursor = Cursors.Hand;
                c.Click += (s, e) => action();
            }
        }

        // ---------- show / hide password ----------

        /// <summary>A small eye drawn in code (no image files needed). slashed = "password is visible".</summary>
        public static Bitmap EyeIcon(bool slashed)
        {
            var bmp = new Bitmap(24, 24);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var pen = new Pen(Color.DimGray, 2f))
            using (var fill = new SolidBrush(Color.DimGray))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawEllipse(pen, 2, 6, 20, 12);
                g.FillEllipse(fill, 9, 9, 6, 6);
                if (slashed) g.DrawLine(pen, 4, 21, 20, 3);
            }
            return bmp;
        }

        /// <summary>Puts an eye icon inside a Guna2TextBox that toggles between masked and visible text.</summary>
        public static void AddPasswordToggle(Guna2TextBox box)
        {
            Image eye = EyeIcon(false);        // shown while the password is hidden
            Image eyeSlash = EyeIcon(true);    // shown while the password is visible

            box.IconRightSize = new Size(22, 22);
            box.IconRightCursor = Cursors.Hand;
            box.IconRight = box.UseSystemPasswordChar ? eye : eyeSlash;
            box.IconRightClick += (s, e) =>
            {
                bool show = box.UseSystemPasswordChar;     // currently hidden -> reveal
                box.UseSystemPasswordChar = !show;
                box.IconRight = show ? eyeSlash : eye;
            };
        }

        // ---------- auto refresh ----------

        /// <summary>
        /// Runs <paramref name="action"/> every few seconds while the form is open, visible and not
        /// covered by a popup. Errors are ignored (the next tick simply tries again).
        /// </summary>
        public static void AutoRefresh(Form form, int seconds, Action action)
        {
            var timer = new System.Windows.Forms.Timer { Interval = seconds * 1000 };
            timer.Tick += (s, e) =>
            {
                if (!form.Visible || !form.CanFocus) return;
                try { action(); } catch (Exception) { }
            };
            form.FormClosed += (s, e) => { timer.Stop(); timer.Dispose(); };
            timer.Start();
        }

        // ---------- search ----------

        /// <summary>
        /// Real placeholder text, live search (300 ms after typing stops) and the magnifier button.
        /// </summary>
        public static void SetupSearch(Guna2TextBox box, Guna2ImageButton button,
                                       string placeholder, Action<string> run)
        {
            box.DefaultText = "";
            box.Text = "";
            box.PlaceholderText = placeholder;

            var timer = new System.Windows.Forms.Timer { Interval = 300 };
            timer.Tick += (s, e) => { timer.Stop(); run(box.Text.Trim()); };

            box.TextChanged += (s, e) => { timer.Stop(); timer.Start(); };
            button.Click += (s, e) => { timer.Stop(); run(box.Text.Trim()); };
        }
    }
}
