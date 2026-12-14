using System;
using System.Runtime.InteropServices;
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
        // OWASP's recommendation for PBKDF2-HMAC-SHA256. About 0.1 s per hash with the native
        // implementation below. Changing this is safe: NeedsRehash upgrades stored hashes on the next login.
        private const int Iterations = 600000;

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

        /// <summary>
        /// The stamp for a user's current sign-ins. It changes when the password changes and when the
        /// user picks "Sign out of all devices" (which bumps <paramref name="securityVersion"/>).
        /// Version 0 gives the same value as the old single-argument stamp, so nobody is signed out
        /// just by deploying this.
        /// </summary>
        public static string GetSecurityStamp(string storedHash, int securityVersion)
        {
            if (securityVersion == 0) return GetSecurityStamp(storedHash);
            if (storedHash == null) return string.Empty;
            using (var sha = SHA256.Create())
            {
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes("stamp:" + storedHash + "|v" + securityVersion)));
            }
        }

        private static readonly Lazy<string> DummyHash = new Lazy<string>(() => HashPassword("not-a-real-password-" + Guid.NewGuid().ToString("N")));

        /// <summary>
        /// Spends the same time as checking a real password. Called when the username doesn't exist,
        /// so response times don't reveal which usernames are taken.
        /// </summary>
        public static void SimulateVerify(string password)
        {
            VerifyPassword(password ?? string.Empty, DummyHash.Value);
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
            byte[] passwordBytes = Encoding.UTF8.GetBytes(password);

            // Windows' native CNG implementation is roughly 10x faster than .NET Framework's managed
            // Rfc2898DeriveBytes, which is what made logins slow. The output is identical.
            byte[] native = NativePbkdf2.TryDerive(passwordBytes, salt, iterations, length);
            if (native != null)
            {
                return native;
            }

            using (var pbkdf2 = new Rfc2898DeriveBytes(passwordBytes, salt, iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(length);
            }
        }

        /// <summary>PBKDF2-HMAC-SHA256 through bcrypt.dll (Windows CNG). Returns null if unavailable.</summary>
        private static class NativePbkdf2
        {
            private const int BCRYPT_ALG_HANDLE_HMAC_FLAG = 0x00000008;
            private static volatile bool unavailable;

            [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)]
            private static extern int BCryptOpenAlgorithmProvider(out IntPtr phAlgorithm, string pszAlgId, string pszImplementation, int dwFlags);

            [DllImport("bcrypt.dll")]
            private static extern int BCryptCloseAlgorithmProvider(IntPtr hAlgorithm, int dwFlags);

            [DllImport("bcrypt.dll")]
            private static extern int BCryptDeriveKeyPBKDF2(IntPtr hPrf, byte[] pbPassword, int cbPassword, byte[] pbSalt, int cbSalt,
                ulong cIterations, byte[] pbDerivedKey, int cbDerivedKey, int dwFlags);

            public static byte[] TryDerive(byte[] password, byte[] salt, int iterations, int length)
            {
                if (unavailable) return null;

                IntPtr alg = IntPtr.Zero;
                try
                {
                    if (BCryptOpenAlgorithmProvider(out alg, "SHA256", null, BCRYPT_ALG_HANDLE_HMAC_FLAG) != 0)
                    {
                        unavailable = true;
                        return null;
                    }

                    var output = new byte[length];
                    int status = BCryptDeriveKeyPBKDF2(alg, password, password.Length, salt, salt.Length, (ulong)iterations, output, length, 0);
                    return status == 0 ? output : null;
                }
                catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
                {
                    unavailable = true;
                    return null;
                }
                finally
                {
                    if (alg != IntPtr.Zero) BCryptCloseAlgorithmProvider(alg, 0);
                }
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
