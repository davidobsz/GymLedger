using System;
using System.Security.Cryptography;
using System.Text;

namespace GymLedger.Helpers.PasswordHelper
{
    /// <summary>
    /// Hashes and verifies passwords with salted PBKDF2 (HMAC-SHA256).
    ///
    /// Stored format: PBKDF2$&lt;iterations&gt;$&lt;base64 salt&gt;$&lt;base64 hash&gt;  (about 90 chars, fits the 128 char column)
    ///
    /// Older accounts still hold an unsalted SHA-256 hex hash. <see cref="VerifyPassword"/> accepts those,
    /// and <see cref="NeedsRehash"/> tells the caller to upgrade the stored value after a successful login.
    /// </summary>
    public static class PasswordHelper
    {
        private const string Prefix = "PBKDF2";
        private const int SaltSize = 16;      // 128 bit
        private const int HashSize = 32;      // 256 bit
        // About 0.5 s per hash on .NET Framework 4.8. OWASP's current figure for PBKDF2-HMAC-SHA256 is 600,000,
        // but .NET Framework's implementation is slow and change-password verifies up to 5 old hashes.
        // Raising this later is safe: NeedsRehash upgrades stored hashes on the next login.
        private const int Iterations = 310000;

        /// <summary>Creates a new salted hash for storing in the database.</summary>
        public static string HashPassword(string password)
        {
            if (password == null) throw new ArgumentNullException(nameof(password));

            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            byte[] hash = Derive(password, salt, Iterations, HashSize);

            return string.Join("$", Prefix, Iterations.ToString(), Convert.ToBase64String(salt), Convert.ToBase64String(hash));
        }

        /// <summary>Checks a plain-text password against a stored hash (new PBKDF2 or legacy SHA-256).</summary>
        public static bool VerifyPassword(string password, string storedHash)
        {
            if (password == null || string.IsNullOrEmpty(storedHash)) return false;

            if (IsPbkdf2(storedHash))
            {
                var parts = storedHash.Split('$');
                if (parts.Length != 4) return false;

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
                return FixedTimeEquals(actual, expected);
            }

            // Legacy unsalted SHA-256 hex hash
            byte[] legacyActual = Encoding.ASCII.GetBytes(LegacySha256Hex(password));
            byte[] legacyExpected = Encoding.ASCII.GetBytes(storedHash);
            return FixedTimeEquals(legacyActual, legacyExpected);
        }

        /// <summary>True when the stored hash uses the old format or fewer iterations than today's setting.</summary>
        public static bool NeedsRehash(string storedHash)
        {
            if (!IsPbkdf2(storedHash)) return true;

            var parts = storedHash.Split('$');
            int iterations;
            return parts.Length != 4 || !int.TryParse(parts[1], out iterations) || iterations < Iterations;
        }

        /// <summary>
        /// A short value derived from the stored hash, kept in the encrypted auth cookie.
        /// It changes whenever the password changes, which signs out old sessions,
        /// without putting the hash itself in the cookie.
        /// </summary>
        public static string GetSecurityStamp(string storedHash)
        {
            if (storedHash == null) return string.Empty;
            using (var sha = SHA256.Create())
            {
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes("stamp:" + storedHash)));
            }
        }

        public static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null) return false;
            return FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
        }

        private static bool IsPbkdf2(string storedHash)
        {
            return storedHash != null && storedHash.StartsWith(Prefix + "$", StringComparison.Ordinal);
        }

        private static byte[] Derive(string password, byte[] salt, int iterations, int length)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(length);
            }
        }

        private static string LegacySha256Hex(string password)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(password));
                var builder = new StringBuilder(bytes.Length * 2);
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString();
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }
            return diff == 0;
        }
    }
}
