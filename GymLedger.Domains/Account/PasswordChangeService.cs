using GymLedger.Data;
using GymLedger.Helpers.PasswordHelper;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Profile;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GymLedger.Domains.Account
{
    /// <summary>
    /// Password change rules shared by the website (Profile) and the API (Account).
    /// The two used to carry identical copies of this code; only the wording of the
    /// wrong-password error and what happens after the change differ, and those stay
    /// with each caller.
    /// </summary>
    public static class PasswordChangeService
    {
        /// <summary>Checks the form fields before touching the database.</summary>
        public static void ValidateInput(ChangePasswordView view)
        {
            if (view.CurrentPassword == null)
            {
                throw new Exception("Current password cannot be empty");
            }

            if (view.NewPassword == null)
            {
                throw new Exception("New password field cannot be empty");
            }
            if (view.ConfirmNewPassword == null)
            {
                throw new Exception("Confirm new password field cannot be empty");
            }

            if (view.NewPassword != view.ConfirmNewPassword)
            {
                throw new Exception("New Password and Confirm New Password do not match");
            }

            LoginGuard.ValidateNewPassword(view.NewPassword, view.CurrentPassword);
        }

        /// <summary>
        /// Checks the current password (counting failures towards the 15 minute lockout)
        /// and that the new password is not one of the last five.
        /// </summary>
        public static void VerifyCanChange(string username, ChangePasswordView view, string wrongPasswordMessage)
        {
            using (DataContext db = new DataContext())
            {
                bool exists = db.Users.Any(u => u.Username == username);

                if (!exists)
                {
                    throw new Exception("Could not find user");
                }

                var user = db.Users.Where(u => u.Username == username).FirstOrDefault();
                var previousPasswords = db.PreviousPasswords.Where(u => u.UserId == user.Id).OrderByDescending(u => u.DateAdded).Take(5).ToList();

                if (user.IsLockedOut)
                {
                    if (user.LockedOutDate.Value.AddMinutes(15) > DateTime.UtcNow)
                    {
                        throw new Exception("You have been locked out of your account for multiple failed login attempts");
                    }

                    if (user.LockedOutDate.Value.AddMinutes(15) < DateTime.UtcNow)
                    {
                        user.LockedOutDate = null;
                        user.IsLockedOut = false;
                        user.FailedLoginAttempts = 0;

                        db.SaveChanges();
                    }
                }

                if (!PasswordHelper.VerifyPassword(view.CurrentPassword, user.Password))
                {
                    user.FailedLoginAttempts += 1;
                    db.SaveChanges();

                    if (user.FailedLoginAttempts > 4)
                    {
                        user.LockedOutDate = DateTime.UtcNow;
                        user.IsLockedOut = true;

                        db.SaveChanges();

                        throw new Exception("You have been locked out of your account for multiple failed login attempts");
                    }

                    throw new Exception(wrongPasswordMessage);
                }

                foreach (var pass in previousPasswords)
                {
                    if (PasswordHelper.VerifyPassword(view.NewPassword, pass.Password))
                    {
                        throw new Exception("New Password cannot be the same as previous passwords");
                    }
                }
            }
        }

        /// <summary>
        /// Stores the new hash, keeps the old one in the previous-passwords history
        /// (trimmed to the most recent five) and returns the updated user.
        /// </summary>
        public static User Change(string username, string newPassword)
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == username);

                if (user.PreviousPasswords == null)
                {
                    user.PreviousPasswords = new List<PreviousPassword>();
                }

                var previousPasswords = db.PreviousPasswords
                                        .Where(u => u.UserId == user.Id)
                                        .OrderByDescending(u => u.DateAdded)
                                        .ToList();

                // remove any passwords after the 4th most recent one
                db.PreviousPasswords.RemoveRange(previousPasswords.Skip(4));

                PreviousPassword previousPassword = new PreviousPassword
                {
                    Password = user.Password,
                    User = user,
                    UserId = user.Id,
                    DateAdded = DateTime.UtcNow,
                    DateModified = DateTime.UtcNow,
                };

                user.PreviousPasswords.Add(previousPassword);
                user.Password = PasswordHelper.HashPassword(newPassword);
                db.SaveChanges();
                Helpers.CookieAuth.AuthCookieHelper.ForgetUser(user.Username);

                return user;
            }
        }
    }
}
