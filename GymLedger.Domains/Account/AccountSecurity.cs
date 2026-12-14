using GymLedger.Data;
using GymLedger.Helpers.JwtAuth;
using GymLedger.Models.Models;
using System;
using System.Linq;

namespace GymLedger.Domains.Account
{
    public static class AccountSecurity
    {
        /// <summary>
        /// Signs the user out everywhere: every website session (auth cookie), every app access token
        /// and every refresh token stops working. The caller saves.
        /// </summary>
        public static void SignOutEverywhere(DataContext db, User user)
        {
            user.SecurityVersion += 1;
            user.DateModified = DateTime.UtcNow;
            RefreshTokenHelper.RevokeAll(db, user.Id);
            Helpers.CookieAuth.AuthCookieHelper.ForgetUser(user.Username);
        }

        /// <summary>Same as above for a username, with its own database context. Saves.</summary>
        public static void SignOutEverywhere(string username)
        {
            using (var db = new DataContext())
            {
                var user = string.IsNullOrEmpty(username) ? null : db.Users.FirstOrDefault(u => u.Username == username);
                if (user == null) throw new UnauthorizedAccessException("Please log in again");

                SignOutEverywhere(db, user);
                db.SaveChanges();
                Helpers.CookieAuth.AuthCookieHelper.ForgetUser(user.Username);
            }
        }

        /// <summary>
        /// Rows that point at a user without a cascading foreign key, so the database can't remove them
        /// when the user is deleted: friendships, blocks either way, and kudos they gave. The caller saves.
        /// (Kudos on the user's own sessions and goals go with them; refresh tokens cascade.)
        /// </summary>
        public static void RemoveSocialRows(DataContext db, int userId)
        {
            db.Friendships.RemoveRange(db.Friendships.Where(f => f.RequesterId == userId || f.AddresseeId == userId));
            db.BlockedUsers.RemoveRange(db.BlockedUsers.Where(b => b.BlockerId == userId || b.BlockedId == userId));
            db.Kudos.RemoveRange(db.Kudos.Where(k => k.UserId == userId));
            db.GoalKudos.RemoveRange(db.GoalKudos.Where(k => k.UserId == userId));
        }
    }
}
