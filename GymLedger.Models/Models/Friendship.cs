using System;

namespace GymLedger.Models.Models
{
    public enum FriendshipStatus
    {
        /// <summary>Sent by the requester, waiting for the addressee to accept.</summary>
        Pending = 1,
        Accepted = 2
    }

    /// <summary>
    /// A friend request, and once accepted, a friendship. One row per pair of users.
    /// The two user ids deliberately have no navigation properties: two cascading foreign keys
    /// to Users aren't allowed by SQL Server, so deleting a user removes its rows in code.
    /// </summary>
    public class Friendship : BaseModel
    {
        public string UniqueId { get; set; }
        public int RequesterId { get; set; }
        public int AddresseeId { get; set; }
        public FriendshipStatus Status { get; set; }
        public DateTime? AcceptedDate { get; set; }
    }

    /// <summary>What a user shows their friends. A user without a row gets the defaults below.</summary>
    public class FriendSettings : BaseModel
    {
        public int UserId { get; set; }
        public User User { get; set; }

        /// <summary>Sessions, volume and training streak.</summary>
        public bool ShareActivity { get; set; } = true;

        /// <summary>Estimated one rep max for each lift, from logged sets.</summary>
        public bool ShareStrength { get; set; } = true;

        /// <summary>Lift goals and their progress.</summary>
        public bool ShareGoals { get; set; } = true;

        /// <summary>Bodyweight goals. Off unless switched on, even when goals are shared.</summary>
        public bool ShareBodyweight { get; set; }

        /// <summary>Running fasts and fasting totals.</summary>
        public bool ShareFasting { get; set; } = true;

        /// <summary>Runs, rides and other cardio: distance, time and pace. GPS routes are never shared.</summary>
        public bool ShareCardio { get; set; } = true;
    }
}
