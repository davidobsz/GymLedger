using GymLedger.Data;
using GymLedger.Helpers.PasswordHelper;
using GymLedger.Helpers.RateLimiting;
using GymLedger.Models.Models;
using System;
using System.Linq;

namespace GymLedger.Domains.Account
{
    /// <summary>
    /// The one place that checks a username and password, for the website and the API.
    ///
    ///  - Per account: 5 wrong passwords in a row lock the account for 15 minutes (stored in the database).
    ///  - Per IP address: 10 failed logins in 15 minutes block further attempts from that address for a
    ///    while, whichever usernames they try. That stops one machine guessing many accounts, which the
    ///    per-account lockout alone doesn't.
    ///  - Unknown usernames and wrong passwords get the same message and take the same time, so the
    ///    login form can't be used to find out which usernames exist.
    /// </summary>
    public static class LoginGuard
    {
        public const int MaxFailedAttempts = 5;
        public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        public const int MaxFailuresPerIp = 10;
        public static readonly TimeSpan IpWindow = TimeSpan.FromMinutes(15);

        // Also cap how often one address can even try, successful or not (scripts hammering the form)
        public const int MaxAttemptsPerIp = 60;
        public static readonly TimeSpan IpAttemptWindow = TimeSpan.FromMinutes(15);

        public const string WrongCredentials = "Username or password is incorrect";

        /// <summary>Returns the tracked user when the password is right; otherwise throws a message for the user.</summary>
        public static User Verify(DataContext db, string username, string password)
        {
            var ip = ClientIp.Current();
            var failKey = "login-fail-ip:" + ip;
            var tryKey = "login-try-ip:" + ip;
            TimeSpan wait;

            if (RateLimiter.IsLimited(failKey, MaxFailuresPerIp, IpWindow, out wait))
            {
                throw new Exception("Too many failed logins from your network. Please wait " + RateLimiter.Describe(wait) + " and try again.");
            }
            if (!RateLimiter.TryHit(tryKey, MaxAttemptsPerIp, IpAttemptWindow, out wait))
            {
                throw new Exception("Too many login attempts from your network. Please wait " + RateLimiter.Describe(wait) + " and try again.");
            }

            username = (username ?? string.Empty).Trim();
            if (password == null || password.Length > MaxPasswordLength || username.Length > 100)
            {
                RateLimiter.Record(failKey);
                throw new Exception(WrongCredentials);
            }

            var user = string.IsNullOrEmpty(username) ? null : db.Users.FirstOrDefault(u => u.Username == username);

            if (user == null)
            {
                PasswordHelper.SimulateVerify(password);
                RateLimiter.Record(failKey);
                throw new Exception(WrongCredentials);
            }

            var now = DateTime.UtcNow;

            if (user.IsLockedOut && user.LockedOutDate.HasValue)
            {
                var until = user.LockedOutDate.Value + LockoutDuration;
                if (until > now)
                {
                    RateLimiter.Record(failKey);
                    throw new Exception("This account is locked after too many wrong passwords. Try again in " + RateLimiter.Describe(until - now) + ".");
                }

                // Lockout is over: start counting again
                user.IsLockedOut = false;
                user.LockedOutDate = null;
                user.FailedLoginAttempts = 0;
            }

            if (!PasswordHelper.VerifyPassword(password, user.Password))
            {
                user.FailedLoginAttempts += 1;
                RateLimiter.Record(failKey);

                if (user.FailedLoginAttempts >= MaxFailedAttempts)
                {
                    user.IsLockedOut = true;
                    user.LockedOutDate = now;
                    db.SaveChanges();
                    throw new Exception("Too many wrong passwords. This account is locked for " + RateLimiter.Describe(LockoutDuration) + ".");
                }

                db.SaveChanges();
                throw new Exception(WrongCredentials);
            }

            // Right password: clear the counters and upgrade old hashes
            user.FailedLoginAttempts = 0;
            user.IsLockedOut = false;
            user.LockedOutDate = null;
            if (PasswordHelper.NeedsRehash(user.Password))
            {
                // Changes the security stamp too, which is fine: this login issues a fresh cookie/token
                user.Password = PasswordHelper.HashPassword(password);
            }
            db.SaveChanges();
            Helpers.CookieAuth.AuthCookieHelper.ForgetUser(user.Username);

            return user;
        }

        /// <summary>
        /// Rules for new usernames: 3 to 30 letters, digits, dots, dashes or underscores. Friends find
        /// each other by username, so this keeps out spaces, look-alike characters and markup.
        /// Existing accounts keep whatever name they have.
        /// </summary>
        public static void ValidateNewUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) throw new Exception("Username is empty");
            if (username != username.Trim()) throw new Exception("Usernames can't start or end with a space");
            if (username.Length < 3 || username.Length > 30) throw new Exception("Usernames must be 3 to 30 characters long");
            if (!System.Text.RegularExpressions.Regex.IsMatch(username, @"^[A-Za-z0-9._-]+$"))
            {
                throw new Exception("Usernames can only use letters, numbers, dots, dashes and underscores");
            }
        }

        /// <summary>Longest password accepted anywhere. PBKDF2 on huge inputs is slow, so this stops it being used to tie up the server.</summary>
        public const int MaxPasswordLength = 128;

        /// <summary>
        /// The register rules (8+ characters, a number, a special character) for a changed password.
        /// Changing your password used to accept anything, even "a".
        /// </summary>
        public static void ValidateNewPassword(string password, string currentPassword)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8) throw new Exception("Password must have at least 8 characters");
            if (password.Length > MaxPasswordLength) throw new Exception("Password can't be longer than " + MaxPasswordLength + " characters");
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, @"\d")) throw new Exception("Password must contain at least 1 number");
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, @"[\W_]")) throw new Exception("Password must contain at least 1 special character");
            if (password == currentPassword) throw new Exception("Your new password has to be different from your current one");
        }

        /// <summary>Limits account creation per IP address: 5 an hour.</summary>
        public static void CheckRegistrationRate()
        {
            TimeSpan wait;
            if (!RateLimiter.TryHit("register-ip:" + ClientIp.Current(), 5, TimeSpan.FromHours(1), out wait))
            {
                throw new Exception("Too many new accounts from your network. Please try again in " + RateLimiter.Describe(wait) + ".");
            }
        }
    }
}
