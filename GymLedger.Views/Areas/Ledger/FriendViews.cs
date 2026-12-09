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

        public FriendActivityView Activity { get; set; }
        public List<FriendLiftView> Lifts { get; set; }
        public FriendGoalsView Goals { get; set; }
        public FriendFastingView Fasting { get; set; }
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
        public string Username { get; set; }
    }
}
