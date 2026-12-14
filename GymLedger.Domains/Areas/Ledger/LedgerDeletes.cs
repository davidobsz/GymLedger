using GymLedger.Data;
using GymLedger.Models.Models;
using System;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger
{
    /// <summary>
    /// Ownership-checked deletes shared by the website and the API handlers,
    /// which used to carry identical copies of this code.
    /// </summary>
    public static class LedgerDeletes
    {
        public const string SessionNotFound = "This session does not exist";
        public const string OneRepMaxNotFound = "Cannot find one rep max to delete";

        public static void EnsureSessionExists(string uniqueId, string username)
        {
            using (DataContext db = new DataContext())
            {
                if (!db.Sessions.Any(s => s.UniqueId == uniqueId && s.User.Username == username))
                {
                    throw new Exception(SessionNotFound);
                }
            }
        }

        /// <summary>Deletes one of the user's sessions and returns it.</summary>
        public static Session DeleteSession(string uniqueId, string username)
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == username);

                var session = db.Sessions.SingleOrDefault(e => e.UniqueId == uniqueId && e.UserId == user.Id);

                if (session == null)
                {
                    throw new Exception(SessionNotFound);
                }

                db.Sessions.Remove(session);
                db.SaveChanges();

                return session;
            }
        }

        public static void EnsureOneRepMaxExists(string uniqueId, string username)
        {
            using (DataContext db = new DataContext())
            {
                if (!db.OneRepMaxes.Any(e => e.UniqueId == uniqueId && e.User.Username == username))
                {
                    throw new Exception(OneRepMaxNotFound);
                }
            }
        }

        public static void DeleteOneRepMax(string uniqueId, string username)
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == username);

                var orm = db.OneRepMaxes.SingleOrDefault(r => r.UniqueId == uniqueId && r.UserId == user.Id);

                if (orm == null)
                {
                    throw new Exception(OneRepMaxNotFound);
                }

                db.OneRepMaxes.Remove(orm);
                db.SaveChanges();
            }
        }
    }
}
