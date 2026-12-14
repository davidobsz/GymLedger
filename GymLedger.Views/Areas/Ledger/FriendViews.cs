using System.Collections.Generic;

namespace GymLedger.Views.Areas.Ledger
{
    /// <summary>Everything the Friends page needs, in one request.</summary>
    public class FriendsView
    {
        public string Me { get; set; }
        public FriendSettingsView Settings { get; set; }
        public List<FriendView> Friends { get; set; } = new List<FriendView>();
        public List<FriendRequestView> Incoming { get; set; } = new List<FriendRequestView>();
        public List<FriendRequestView> Outgoing { get; set; } = new List<FriendRequestView>();
        public List<BlockedUserView> Blocked { get; set; } = new List<BlockedUserView>();

        /// <summary>You first, then your friends. Only what each person shares is filled in.</summary>
        public List<FriendStatsView> People { get; set; } = new List<FriendStatsView>();
    }

    public class FriendSettingsView
    {
        public bool ShareActivity { get; set; }
        public bool ShareStrength { get; set; }
        public bool ShareGoals { get; set; }
        public bool ShareBodyweight { get; set; }
        public bool ShareFasting { get; set; }
        public bool ShareCardio { get; set; }
    }

    public class FriendView
    {
        /// <summary>The friendship's id, used to remove the friend.</summary>
        public string UniqueId { get; set; }
        public string Username { get; set; }
        public string SinceIso { get; set; }
    }

    public class FriendRequestView
    {
        public string UniqueId { get; set; }
        public string Username { get; set; }
        public string SentIso { get; set; }
    }

    public class FriendStatsView
    {
        public string Username { get; set; }
        public bool IsMe { get; set; }

        // What this person shares (always true for yourself)
        public bool SharesActivity { get; set; }
        public bool SharesStrength { get; set; }
        public bool SharesGoals { get; set; }
        public bool SharesFasting { get; set; }
        public bool SharesCardio { get; set; }

        public FriendActivityView Activity { get; set; }
        public List<FriendLiftView> Lifts { get; set; }
        public FriendGoalsView Goals { get; set; }
        public FriendFastingView Fasting { get; set; }
        public FriendCardioView Cardio { get; set; }
    }

    /// <summary>Cardio totals for the last 30 days. Never includes GPS routes.</summary>
    public class FriendCardioView
    {
        public int Activities30Days { get; set; }
        public double DistanceKm30Days { get; set; }
        public int Seconds30Days { get; set; }

        /// <summary>Longest run in the last 30 days, in km.</summary>
        public double LongestRunKm30Days { get; set; }

        /// <summary>Best 5K time ever, in seconds, from runs.</summary>
        public double? Best5kSeconds { get; set; }
    }

    public class FriendActivityView
    {
        public int SessionsThisWeek { get; set; }
        public int Sessions30Days { get; set; }
        public int Sets30Days { get; set; }

        /// <summary>Weight x reps over every set in the last 30 days, in kg.</summary>
        public double Volume30Days { get; set; }

        /// <summary>Weeks in a row, up to this one, with at least one session.</summary>
        public int StreakWeeks { get; set; }
        public string LastSessionIso { get; set; }
    }

    public class FriendLiftView
    {
        public string Exercise { get; set; }

        /// <summary>Best estimated one rep max (Epley) from logged sets, in kg.</summary>
        public double EstimatedMax { get; set; }

        /// <summary>The set it came from, e.g. "100 kg × 6".</summary>
        public string BestSet { get; set; }
        public string DateIso { get; set; }
    }

    public class FriendGoalsView
    {
        public int Achieved { get; set; }
        public int AchievedLast30Days { get; set; }
        public List<FriendGoalView> Active { get; set; } = new List<FriendGoalView>();
    }

    public class FriendGoalView
    {
        public string Title { get; set; }
        public int Progress { get; set; }
        public string Status { get; set; }
        public string StatusText { get; set; }
    }

    public class FriendFastingView
    {
        public List<FastView> Running { get; set; } = new List<FastView>();
        public int Completed30Days { get; set; }
        public double Hours30Days { get; set; }
        public double LongestHours30Days { get; set; }
    }

    public class FriendRequestCountView
    {
        public int Count { get; set; }
    }

    public class SendFriendRequestView
    {
        [System.ComponentModel.DataAnnotations.StringLength(100, ErrorMessage = "That username is too long")]
        public string Username { get; set; }
    }

    /// <summary>Someone you've blocked. Only you see this list.</summary>
    public class BlockedUserView
    {
        public string Username { get; set; }
        public string SinceIso { get; set; }
    }

    // -----------------------------------------------------------------------
    // Activity feed
    // -----------------------------------------------------------------------

    public class FriendFeedView
    {
        public List<FeedItemView> Items { get; set; } = new List<FeedItemView>();

        /// <summary>The reactions people can leave, in display order.</summary>
        public List<string> Reactions { get; set; } = new List<string>();
    }

    public class FeedItemView
    {
        /// <summary>"session", "pr", "goal", "fast" or "cardio".</summary>
        public string Type { get; set; }

        public string Username { get; set; }
        public bool IsMine { get; set; }

        /// <summary>When it happened, for sorting: yyyy-MM-ddTHH:mm:ssZ, or a date for sessions.</summary>
        public string WhenIso { get; set; }

        public string Title { get; set; }
        public string Detail { get; set; }

        /// <summary>Set for "session" and "pr" items; kudos are given on sessions.</summary>
        public string SessionId { get; set; }
        public bool IsPr { get; set; }

        /// <summary>Set for "goal" items; kudos on those go on the goal.</summary>
        public string GoalId { get; set; }

        /// <summary>Set for "cardio" items: "Run", "Cycle", ... (picks the icon).</summary>
        public string CardioType { get; set; }

        public List<KudosCountView> Kudos { get; set; } = new List<KudosCountView>();

        /// <summary>The reaction you left, or null.</summary>
        public string MyReaction { get; set; }

        /// <summary>Who reacted, newest first (up to 10), for the tooltip.</summary>
        public List<string> KudosFrom { get; set; } = new List<string>();
    }

    public class KudosCountView
    {
        public string Reaction { get; set; }
        public int Count { get; set; }
    }
}
