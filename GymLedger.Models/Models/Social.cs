namespace GymLedger.Models.Models
{
    /// <summary>
    /// One user blocking another. A blocked user can't send the blocker friend requests, and any
    /// friendship or request between the two is removed. Like Friendship, the two ids have no
    /// navigation properties (SQL Server allows only one cascading path to Users), so deleting a
    /// user removes these rows in code.
    /// </summary>
    public class BlockedUser : BaseModel
    {
        public int BlockerId { get; set; }
        public int BlockedId { get; set; }
    }

    /// <summary>
    /// A reaction a friend left on one of your sessions. One per friend per session; picking a
    /// different reaction replaces it. Deleting the session deletes its kudos (cascade); deleting
    /// the friend who gave it removes it in code.
    /// </summary>
    public class Kudos : BaseModel
    {
        public int SessionId { get; set; }
        public Session Session { get; set; }

        /// <summary>Who gave it.</summary>
        public int UserId { get; set; }

        /// <summary>One of KudosReactions.All: "clap", "muscle" or "fire".</summary>
        public string Reaction { get; set; }
    }

    /// <summary>
    /// A reaction a friend left on one of your goals (shown in the feed when it's achieved). Works like
    /// Kudos: one per friend per goal, deleting the goal deletes its kudos (cascade), deleting the
    /// friend who gave it removes it in code.
    /// </summary>
    public class GoalKudos : BaseModel
    {
        public int GoalId { get; set; }
        public Goal Goal { get; set; }

        /// <summary>Who gave it.</summary>
        public int UserId { get; set; }

        /// <summary>One of KudosReactions.All.</summary>
        public string Reaction { get; set; }
    }

    public static class KudosReactions
    {
        public const string Clap = "clap";
        public const string Muscle = "muscle";
        public const string Fire = "fire";

        public static readonly string[] All = { Clap, Muscle, Fire };
    }
}
