using System;
using System.Data;
using System.Security.Cryptography;

namespace BakbakUI
{
    /// <summary>
    /// PBKDF2-SHA256 password hashing. Stored in Users.PasswordHash as:
    ///   PBKDF2$iterations$saltBase64$hashBase64
    /// (about 90 characters, well inside VARCHAR(255)).
    /// </summary>
    internal static class PasswordHasher
    {
        private const int Iterations = 100000;
        private const int SaltSize = 16;
        private const int KeySize = 32;

        public static string Hash(string password)
        {
            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);

            byte[] key = Derive(password, salt, Iterations, KeySize);
            return "PBKDF2$" + Iterations + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(key);
        }

        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(stored)) return false;

            string[] parts = stored.Split('$');
            if (parts.Length != 4 || parts[0] != "PBKDF2") return false;

            int iterations;
            if (!int.TryParse(parts[1], out iterations) || iterations <= 0) return false;

            byte[] salt, expected;
            try
            {
                salt = Convert.FromBase64String(parts[2]);
                expected = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] actual = Derive(password, salt, iterations, expected.Length);

            // constant-time comparison
            int diff = 0;
            for (int i = 0; i < expected.Length; i++)
                diff |= expected[i] ^ actual[i];
            return diff == 0;
        }

        private static byte[] Derive(string password, byte[] salt, int iterations, int length)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                return kdf.GetBytes(length);
        }
    }

    internal static class Auth
    {
        /// <summary>
        /// Checks username + password + selected role against the Users table.
        /// Throws if the database can't be reached (the caller shows the error).
        /// </summary>
        public static bool TryLogin(UserRole role, string username, string password,
                                    out int userId, out string fullName)
        {
            userId = 0;
            fullName = "";

            DataTable table = Db.Query(
                "SELECT UserID, FullName, PasswordHash, Role, Status FROM Users WHERE Username = @u",
                Db.P("@u", username));

            if (table.Rows.Count == 0) return false;
            DataRow row = table.Rows[0];

            if (!PasswordHasher.Verify(password, Convert.ToString(row["PasswordHash"]))) return false;
            if (Convert.ToString(row["Status"]) != "Active") return false;

            UserRole actual = Convert.ToString(row["Role"]) == "Admin" ? UserRole.Admin : UserRole.Staff;
            if (actual != role) return false;

            userId = Convert.ToInt32(row["UserID"]);
            fullName = Convert.ToString(row["FullName"]);
            return true;
        }
    }
}
