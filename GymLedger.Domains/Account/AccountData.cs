using GymLedger.Data;
using System;

namespace GymLedger.Domains.Account
{
    /// <summary>
    /// Removes everything a user owns when they delete their account.
    ///
    /// Every table is cleared here by name, in one transaction, rather than relying on cascading
    /// foreign keys: several tables (friendships, blocks, kudos given) have no foreign key to Users at
    /// all, and an explicit list means a cascade dropped in a later migration can't silently leave a
    /// user's data behind. Plain SQL is used so large rows such as GPS routes aren't loaded into memory
    /// just to be deleted.
    ///
    /// When you add a table that holds a user's data, add it to the list below.
    /// </summary>
    public static class AccountData
    {
        // Children before parents, so no statement trips a foreign key. @p0 is the user's id.
        static readonly string[] DeleteStatements =
        {
            // Reactions the user gave, and reactions on the user's sessions and goals
            "DELETE FROM dbo.Kudos WHERE UserId = @p0 OR SessionId IN (SELECT Id FROM dbo.Sessions WHERE UserId = @p0)",
            "DELETE FROM dbo.GoalKudos WHERE UserId = @p0 OR GoalId IN (SELECT Id FROM dbo.Goals WHERE UserId = @p0)",

            // Training log
            "DELETE FROM dbo.Sets WHERE SessionId IN (SELECT Id FROM dbo.Sessions WHERE UserId = @p0)",
            "DELETE FROM dbo.Sessions WHERE UserId = @p0",
            "DELETE FROM dbo.OneRepMaxes WHERE UserId = @p0",
            "DELETE FROM dbo.Exercises WHERE UserId = @p0",
            "DELETE FROM dbo.Goals WHERE UserId = @p0",
            "DELETE FROM dbo.Fasts WHERE UserId = @p0",

            // Cardio, including GPS routes (RouteJson) and best efforts
            "DELETE FROM dbo.CardioActivities WHERE UserId = @p0",

            // Body stats (height, weight, birth year, heart rate)
            "DELETE FROM dbo.UserStats WHERE UserId = @p0",

            // Social
            "DELETE FROM dbo.FriendSettings WHERE UserId = @p0",
            "DELETE FROM dbo.Friendships WHERE RequesterId = @p0 OR AddresseeId = @p0",
            "DELETE FROM dbo.BlockedUsers WHERE BlockerId = @p0 OR BlockedId = @p0",

            // Sign-in history and tokens
            "DELETE FROM dbo.RefreshTokens WHERE UserId = @p0",
            "DELETE FROM dbo.PreviousLogins WHERE UserId = @p0",
            "DELETE FROM dbo.PreviousPasswords WHERE UserId = @p0",

            "DELETE FROM dbo.Users WHERE Id = @p0",
        };

        /// <summary>
        /// Permanently deletes the user and all of their data. All or nothing: if any statement fails,
        /// nothing is deleted. Runs straight against the database, so don't save tracked changes to
        /// this user on the same context afterwards.
        /// </summary>
        public static void DeleteAccount(DataContext db, int userId)
        {
            if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));

            using (var transaction = db.Database.BeginTransaction())
            {
                foreach (var sql in DeleteStatements)
                {
                    db.Database.ExecuteSqlCommand(sql, userId);
                }

                transaction.Commit();
            }
        }
    }
}
