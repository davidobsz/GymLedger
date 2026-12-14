using GymLedger.Data;
using GymLedger.Models.Models;
using GymLedger.Views.Account.Login;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;

namespace GymLedger.Helpers.CookieAuth
{
    public static class AuthCookieHelper
    {
        /// <param name="securityStamp">
        /// Value from PasswordHelper.GetSecurityStamp(storedHash). It is checked on every request,
        /// so changing the password signs out existing sessions.
        /// </param>
        public static void CreateAuthCookie(string username, string securityStamp, bool isPersistent)
        {
            var authTicket = new FormsAuthenticationTicket(
                1, // Version
                username, // Username
                DateTime.Now, // Issue date
                DateTime.Now.AddHours(2), // Expiration date
                isPersistent,
                securityStamp // User-specific data
            );

            // Encrypt the ticket
            string encryptedTicket = FormsAuthentication.Encrypt(authTicket);

            // Create a cookie
            var authCookie = new HttpCookie(FormsAuthentication.FormsCookieName, encryptedTicket)
            {
                HttpOnly = true, // Prevent access via JavaScript
                Secure = FormsAuthentication.RequireSSL, // HTTPS only; Web.Release.config turns requireSSL on
                SameSite = SameSiteMode.Lax, // Not sent on cross-site POSTs, iframes or image loads
                Expires = isPersistent ? authTicket.Expiration : DateTime.MinValue
            };

            // Add the cookie to the response
            HttpContext.Current.Response.Cookies.Add(authCookie);


        }

        public static LoginAccountView DecryptAuthCookie(string encryptedCookie)
        {
            try
            {
                var authTicket = FormsAuthentication.Decrypt(encryptedCookie);
                if (authTicket == null)
                {
                    return null;
                }

                return new LoginAccountView
                {
                    Username = authTicket.Name,
                    Password = authTicket.UserData
                };
            }
            catch
            {
                return null; // Decryption failed
            }
        }
        private static readonly object _lock = new object();

        /// <summary>
        /// How long a checked cookie is trusted before the database is asked again. Every signed-in page and
        /// JSON call runs this check, and a page load makes several calls. Signing out everywhere, changing
        /// the password or deleting the account on the website clears the entry straight away; the same
        /// change made through the app's API takes effect on the website within this time.
        /// </summary>
        public static readonly TimeSpan ValidationCacheDuration = TimeSpan.FromSeconds(30);

        private static string ValidationCacheKey(string username)
        {
            return "auth-stamp:" + username;
        }

        /// <summary>Makes the next request for this user check the database again.</summary>
        public static void ForgetUser(string username)
        {
            if (string.IsNullOrEmpty(username)) return;
            HttpRuntime.Cache.Remove(ValidationCacheKey(username));
        }

        public static bool ValidateUser(string username, string securityStamp)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(securityStamp))
            {
                return false;
            }

            // Only matches are cached, so a new cookie (after a password change elsewhere) still goes to the database
            var cached = HttpRuntime.Cache.Get(ValidationCacheKey(username)) as string;
            if (cached != null && PasswordHelper.PasswordHelper.FixedTimeEquals(cached, securityStamp))
            {
                return true;
            }

            using (var db = new DataContext())
            {
                var stored = db.Users
                    .Where(u => u.Username == username)
                    .Select(u => new { u.Password, u.SecurityVersion })
                    .FirstOrDefault();

                if (stored == null || stored.Password == null)
                {
                    return false;
                }

                // Changes when the password changes or the user signs out of all devices
                var current = PasswordHelper.PasswordHelper.GetSecurityStamp(stored.Password, stored.SecurityVersion);
                if (!PasswordHelper.PasswordHelper.FixedTimeEquals(current, securityStamp))
                {
                    return false;
                }

                HttpRuntime.Cache.Insert(ValidationCacheKey(username), current, null,
                    DateTime.UtcNow.Add(ValidationCacheDuration), System.Web.Caching.Cache.NoSlidingExpiration);
                return true;
            }
        }

        public static User getUserIdentity()
        {
            var authCookie = HttpContext.Current.Request.Cookies[FormsAuthentication.FormsCookieName];
            if (authCookie == null)
            {
                return null;  // No cookie = no logged-in user
            }

            var userInfo = DecryptAuthCookie(authCookie.Value);
            if (userInfo == null)
            {
                return null;  // Decryption failed
            }

            return new User { Username = userInfo.Username };
        }

        public static void Logout()
        {
            FormsAuthentication.SignOut();
        }
    }
}
