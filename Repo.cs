using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace BakbakUI
{
    /// <summary>All database queries and changes used by the screens.</summary>
    internal static class Repo
    {
        // "Original" + "2pcs" shown as one text in reports
        private const string ProductLabel =
            "p.Name + CASE WHEN p.SizeOrVariant IS NULL THEN '' ELSE ' (' + p.SizeOrVariant + ')' END";

        private static DataRow First(DataTable t)
        {
            return t.Rows.Count > 0 ? t.Rows[0] : null;
        }

        // =====================================================================
        // Products
        // =====================================================================

        private const string ProductSelect =
            "p.ProductID, p.ProductCode, p.Name, p.SizeOrVariant, c.CategoryName, s.Name AS SupplierName, p.UnitPrice, p.Status " +
            "FROM Products p " +
            "JOIN Categories c ON c.CategoryID = p.CategoryID " +
            "JOIN Suppliers s ON s.SupplierID = p.SupplierID ";

        public static DataTable Products(string search)
        {
            return Db.Query(
                "SELECT " + ProductSelect +
                "WHERE p.ProductCode LIKE @q OR p.Name LIKE @q OR p.SizeOrVariant LIKE @q OR c.CategoryName LIKE @q " +
                "ORDER BY p.ProductID",
                Db.P("@q", Db.Like(search)));
        }

        public static DataTable RecentProducts(int count)
        {
            return Db.Query("SELECT TOP (@n) " + ProductSelect + "ORDER BY p.ProductID DESC",
                Db.P("@n", count));
        }

        public static DataRow Product(int id)
        {
            return First(Db.Query("SELECT * FROM Products WHERE ProductID = @id", Db.P("@id", id)));
        }

        public static void SaveProduct(int? id, string code, string name, string variant,
            int categoryId, int supplierId, decimal price, int stock, int minStock,
            DateTime? expiry, string status)
        {
            string sql = id.HasValue
                ? "UPDATE Products SET ProductCode=@code, Name=@name, SizeOrVariant=@variant, CategoryID=@cat, " +
                  "SupplierID=@sup, UnitPrice=@price, CurrentStock=@stock, MinimumStockThreshold=@min, " +
                  "ExpirationDate=@exp, Status=@status WHERE ProductID=@id"
                : "INSERT INTO Products (ProductCode, Name, SizeOrVariant, CategoryID, SupplierID, UnitPrice, " +
                  "CurrentStock, MinimumStockThreshold, ExpirationDate, Status) " +
                  "VALUES (@code, @name, @variant, @cat, @sup, @price, @stock, @min, @exp, @status)";

            Db.Execute(sql,
                Db.P("@id", id), Db.P("@code", code), Db.P("@name", name), Db.P("@variant", variant),
                Db.P("@cat", categoryId), Db.P("@sup", supplierId), Db.P("@price", price),
                Db.P("@stock", stock), Db.P("@min", minStock),
                new SqlParameter("@exp", SqlDbType.Date) { Value = expiry.HasValue ? (object)expiry.Value.Date : DBNull.Value },
                Db.P("@status", status));
        }

        public static void DeleteProduct(int id)
        {
            Db.Execute("DELETE FROM Products WHERE ProductID = @id", Db.P("@id", id));
        }

        public static void SetProductStatus(int id, string status)
        {
            Db.Execute("UPDATE Products SET Status = @s WHERE ProductID = @id",
                Db.P("@s", status), Db.P("@id", id));
        }

        public static void UpdatePrice(int productId, decimal price)
        {
            Db.Execute("UPDATE Products SET UnitPrice = @p WHERE ProductID = @id",
                Db.P("@p", price), Db.P("@id", productId));
        }

        /// <summary>Everything the menu screens need to show a price and stock.</summary>
        public static DataTable MenuProducts()
        {
            return Db.Query(
                "SELECT p.ProductID, p.ProductCode, p.Name, p.SizeOrVariant, p.UnitPrice, p.CurrentStock, p.Status, " +
                "c.CategoryCode, c.CategoryName " +
                "FROM Products p JOIN Categories c ON c.CategoryID = p.CategoryID");
        }

        // =====================================================================
        // Categories
        // =====================================================================

        public static DataTable Categories(string search)
        {
            return Db.Query(
                "SELECT CategoryID, CategoryCode, CategoryName FROM Categories " +
                "WHERE CategoryCode LIKE @q OR CategoryName LIKE @q ORDER BY CategoryID",
                Db.P("@q", Db.Like(search)));
        }

        public static DataRow Category(int id)
        {
            return First(Db.Query("SELECT * FROM Categories WHERE CategoryID = @id", Db.P("@id", id)));
        }

        public static void SaveCategory(int? id, string code, string name)
        {
            string sql = id.HasValue
                ? "UPDATE Categories SET CategoryCode=@code, CategoryName=@name WHERE CategoryID=@id"
                : "INSERT INTO Categories (CategoryCode, CategoryName) VALUES (@code, @name)";
            Db.Execute(sql, Db.P("@id", id), Db.P("@code", code), Db.P("@name", name));
        }

        public static int ProductCountInCategory(int id)
        {
            return Db.Count("SELECT COUNT(*) FROM Products WHERE CategoryID = @id", Db.P("@id", id));
        }

        public static void DeleteCategory(int id)
        {
            Db.Execute("DELETE FROM Categories WHERE CategoryID = @id", Db.P("@id", id));
        }

        // =====================================================================
        // Suppliers
        // =====================================================================

        public static DataTable Suppliers(string search)
        {
            return Db.Query(
                "SELECT SupplierID, SupplierCode, Name, ContactPerson, ContactNumber, City FROM Suppliers " +
                "WHERE SupplierCode LIKE @q OR Name LIKE @q OR ContactPerson LIKE @q OR City LIKE @q " +
                "ORDER BY SupplierID",
                Db.P("@q", Db.Like(search)));
        }

        public static DataRow Supplier(int id)
        {
            return First(Db.Query("SELECT * FROM Suppliers WHERE SupplierID = @id", Db.P("@id", id)));
        }

        public static void SaveSupplier(int? id, string code, string name, string contact, string number, string city)
        {
            string sql = id.HasValue
                ? "UPDATE Suppliers SET SupplierCode=@code, Name=@name, ContactPerson=@contact, " +
                  "ContactNumber=@number, City=@city WHERE SupplierID=@id"
                : "INSERT INTO Suppliers (SupplierCode, Name, ContactPerson, ContactNumber, City) " +
                  "VALUES (@code, @name, @contact, @number, @city)";
            Db.Execute(sql, Db.P("@id", id), Db.P("@code", code), Db.P("@name", name),
                Db.P("@contact", contact), Db.P("@number", number), Db.P("@city", city));
        }

        public static int ProductCountForSupplier(int id)
        {
            return Db.Count("SELECT COUNT(*) FROM Products WHERE SupplierID = @id", Db.P("@id", id));
        }

        public static void DeleteSupplier(int id)
        {
            Db.Execute("DELETE FROM Suppliers WHERE SupplierID = @id", Db.P("@id", id));
        }

        // =====================================================================
        // Users
        // =====================================================================

        public static DataTable Users(string search)
        {
            return Db.Query(
                "SELECT UserID, FullName, Username, Role, Status FROM Users " +
                "WHERE FullName LIKE @q OR Username LIKE @q OR Role LIKE @q ORDER BY UserID",
                Db.P("@q", Db.Like(search)));
        }

        public static DataRow User(int id)
        {
            return First(Db.Query("SELECT UserID, FullName, Username, Role, Status FROM Users WHERE UserID = @id",
                Db.P("@id", id)));
        }

        /// <summary>Pass passwordHash = null to keep the current password.</summary>
        public static void SaveUser(int? id, string fullName, string username, string passwordHash,
                                    string role, string status)
        {
            if (id.HasValue)
            {
                if (passwordHash == null)
                    Db.Execute("UPDATE Users SET FullName=@n, Username=@u, Role=@r, Status=@s WHERE UserID=@id",
                        Db.P("@n", fullName), Db.P("@u", username), Db.P("@r", role),
                        Db.P("@s", status), Db.P("@id", id.Value));
                else
                    Db.Execute("UPDATE Users SET FullName=@n, Username=@u, PasswordHash=@p, Role=@r, Status=@s WHERE UserID=@id",
                        Db.P("@n", fullName), Db.P("@u", username), Db.P("@p", passwordHash),
                        Db.P("@r", role), Db.P("@s", status), Db.P("@id", id.Value));
            }
            else
            {
                Db.Execute("INSERT INTO Users (FullName, Username, PasswordHash, Role, Status) VALUES (@n, @u, @p, @r, @s)",
                    Db.P("@n", fullName), Db.P("@u", username), Db.P("@p", passwordHash),
                    Db.P("@r", role), Db.P("@s", status));
            }
        }

        public static int ActiveAdminCount(int excludingUserId)
        {
            return Db.Count("SELECT COUNT(*) FROM Users WHERE Role='Admin' AND Status='Active' AND UserID <> @id",
                Db.P("@id", excludingUserId));
        }

        public static void SetUserStatus(int id, string status)
        {
            Db.Execute("UPDATE Users SET Status = @s WHERE UserID = @id", Db.P("@s", status), Db.P("@id", id));
        }

        public static void DeleteUser(int id)
        {
            Db.Execute("DELETE FROM Users WHERE UserID = @id", Db.P("@id", id));
        }

        // =====================================================================
        // Codes (PRD-072, CAT-011, SUP-04 ...)
        // =====================================================================

        public static string NextCode(string table, string column, string prefix, int pad)
        {
            object o = Db.Scalar(
                "SELECT MAX(TRY_CAST(SUBSTRING(" + column + ", @n, 20) AS INT)) FROM " + table +
                " WHERE " + column + " LIKE @like",
                Db.P("@n", prefix.Length + 1), Db.P("@like", prefix + "%"));
            int next = ((o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o)) + 1;
            return prefix + next.ToString(new string('0', pad));
        }

        // =====================================================================
        // Dashboard
        // =====================================================================

        public static DataTable LowStock()
        {
            return Db.Query("SELECT ProductID, ProductCode, Name, SizeOrVariant, CurrentStock FROM vw_LowStockAlerts ORDER BY CurrentStock");
        }

        public static DataTable ExpiringSoon()
        {
            return Db.Query("SELECT ProductID, ProductCode, Name, SizeOrVariant, ExpirationDate FROM vw_ExpiryReminders ORDER BY ExpirationDate");
        }

        // =====================================================================
        // Reports
        // =====================================================================

        private const string ReportJoins =
            "FROM Products p " +
            "JOIN Categories c ON c.CategoryID = p.CategoryID " +
            "JOIN Suppliers s ON s.SupplierID = p.SupplierID ";

        private const string ReportFilter =
            "(@cat IS NULL OR p.CategoryID = @cat) AND (@sup IS NULL OR p.SupplierID = @sup) ";

        private const string ReportColumns =
            "SELECT p.ProductCode AS [Code], " + ProductLabel + " AS [Product], c.CategoryName AS [Category], " +
            "s.Name AS [Supplier], p.UnitPrice AS [Unit Price], p.CurrentStock AS [Stock], " +
            "p.MinimumStockThreshold AS [Min Stock], p.ExpirationDate AS [Expires], p.Status AS [Status] ";

        public static DataTable ReportProducts(int? cat, int? sup)
        {
            return Db.Query(
                ReportColumns + ReportJoins + "WHERE " + ReportFilter +
                "ORDER BY c.CategoryName, p.Name, p.SizeOrVariant",
                Db.P("@cat", cat), Db.P("@sup", sup));
        }

        public static DataTable ReportLowStock(int? cat, int? sup)
        {
            return Db.Query(
                ReportColumns + ReportJoins + "WHERE " + ReportFilter +
                "AND p.CurrentStock <= p.MinimumStockThreshold AND p.Status = 'Available' " +
                "ORDER BY p.CurrentStock, p.Name",
                Db.P("@cat", cat), Db.P("@sup", sup));
        }

        public static DataTable ReportExpiring(int? cat, int? sup)
        {
            return Db.Query(
                ReportColumns + ReportJoins + "WHERE " + ReportFilter +
                "AND p.ExpirationDate IS NOT NULL AND p.ExpirationDate <= DATEADD(day, 30, GETDATE()) " +
                "AND p.ExpirationDate >= CAST(GETDATE() AS DATE) " +
                "ORDER BY p.ExpirationDate, p.Name",
                Db.P("@cat", cat), Db.P("@sup", sup));
        }

        public static DataTable ReportSalesByDay()
        {
            return Db.Query(
                "SELECT CAST(OrderDate AS DATE) AS [Date], COUNT(*) AS [Orders], SUM(TotalAmount) AS [Revenue] " +
                "FROM Orders GROUP BY CAST(OrderDate AS DATE) ORDER BY CAST(OrderDate AS DATE) DESC");
        }

        public static DataTable ReportSalesByProduct(int? cat, int? sup)
        {
            return Db.Query(
                "SELECT p.ProductCode AS [Code], " + ProductLabel + " AS [Product], c.CategoryName AS [Category], " +
                "SUM(d.Quantity) AS [Units Sold], SUM(d.Subtotal) AS [Revenue] " +
                "FROM OrderDetails d JOIN Products p ON p.ProductID = d.ProductID " +
                "JOIN Categories c ON c.CategoryID = p.CategoryID " +
                "JOIN Suppliers s ON s.SupplierID = p.SupplierID " +
                "WHERE " + ReportFilter +
                "GROUP BY p.ProductCode, p.Name, p.SizeOrVariant, c.CategoryName " +
                "ORDER BY SUM(d.Subtotal) DESC",
                Db.P("@cat", cat), Db.P("@sup", sup));
        }

        // =====================================================================
        // Orders (staff)
        // =====================================================================

        public static DataTable TodaysOrders()
        {
            return Db.Query(
                "SELECT o.OrderID, o.OrderDate, o.OrderType, u.FullName, " +
                "(SELECT SUM(d.Quantity) FROM OrderDetails d WHERE d.OrderID = o.OrderID) AS Items, o.TotalAmount " +
                "FROM Orders o JOIN Users u ON u.UserID = o.UserID " +
                "WHERE o.OrderDate >= CAST(GETDATE() AS DATE) ORDER BY o.OrderID DESC");
        }

        public static DataTable OrderLines(int orderId)
        {
            return Db.Query(
                "SELECT p.Name, p.SizeOrVariant, d.Quantity, d.Price, d.Subtotal " +
                "FROM OrderDetails d JOIN Products p ON p.ProductID = d.ProductID " +
                "WHERE d.OrderID = @id ORDER BY d.OrderDetailID",
                Db.P("@id", orderId));
        }

        /// <summary>
        /// Saves the order and its lines in one transaction. Prices come from the database (not the
        /// cart) so a price change made in Settings is always respected. The existing trigger
        /// deducts the stock. Throws InvalidOperationException with a readable message when an item
        /// is sold out.
        /// </summary>
        public static int PlaceOrder(int userId, string orderType, IList<CartLine> lines, out decimal total)
        {
            decimal grand = 0;

            int orderId = Db.InTransaction<int>((conn, tx) =>
            {
                var priced = new List<KeyValuePair<CartLine, decimal>>();

                foreach (CartLine line in lines)
                {
                    using (var cmd = new SqlCommand(
                        "SELECT UnitPrice, CurrentStock, Status FROM Products WITH (UPDLOCK, ROWLOCK) WHERE ProductID = @id",
                        conn, tx))
                    {
                        cmd.Parameters.Add(Db.P("@id", line.ProductId));
                        using (SqlDataReader rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read())
                                throw new InvalidOperationException(line.Display + " is no longer on the menu.");

                            decimal price = rd.GetDecimal(0);
                            int stock = rd.GetInt32(1);
                            string status = rd.GetString(2);

                            if (status != "Available")
                                throw new InvalidOperationException(line.Display + " is not available (" + status + ").");
                            if (stock < line.Quantity)
                                throw new InvalidOperationException("Only " + stock + " left of " + line.Display + ".");

                            priced.Add(new KeyValuePair<CartLine, decimal>(line, price));
                        }
                    }
                }

                grand = priced.Sum(p => p.Value * p.Key.Quantity);

                int newId;
                using (var cmd = new SqlCommand(
                    "INSERT INTO Orders (OrderType, UserID, TotalAmount) VALUES (@t, @u, @a); " +
                    "SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                {
                    cmd.Parameters.Add(Db.P("@t", orderType));
                    cmd.Parameters.Add(Db.P("@u", userId));
                    cmd.Parameters.Add(Db.P("@a", grand));
                    newId = (int)cmd.ExecuteScalar();
                }

                foreach (KeyValuePair<CartLine, decimal> p in priced)
                {
                    using (var cmd = new SqlCommand(
                        "INSERT INTO OrderDetails (OrderID, ProductID, Quantity, Price, Subtotal) " +
                        "VALUES (@o, @p, @q, @price, @sub)", conn, tx))
                    {
                        cmd.Parameters.Add(Db.P("@o", newId));
                        cmd.Parameters.Add(Db.P("@p", p.Key.ProductId));
                        cmd.Parameters.Add(Db.P("@q", p.Key.Quantity));
                        cmd.Parameters.Add(Db.P("@price", p.Value));
                        cmd.Parameters.Add(Db.P("@sub", p.Value * p.Key.Quantity));
                        cmd.ExecuteNonQuery();
                    }
                }

                using (var cmd = new SqlCommand(
                    "MERGE DailySalesSummary WITH (HOLDLOCK) AS t " +
                    "USING (SELECT CAST(GETDATE() AS DATE) AS d) AS s ON t.SummaryDate = s.d " +
                    "WHEN MATCHED THEN UPDATE SET TotalOrders = t.TotalOrders + 1, TotalRevenue = t.TotalRevenue + @a " +
                    "WHEN NOT MATCHED THEN INSERT (SummaryDate, TotalOrders, TotalRevenue) VALUES (s.d, 1, @a);",
                    conn, tx))
                {
                    cmd.Parameters.Add(Db.P("@a", grand));
                    cmd.ExecuteNonQuery();
                }

                return newId;
            });

            total = grand;
            return orderId;
        }
    }
}
