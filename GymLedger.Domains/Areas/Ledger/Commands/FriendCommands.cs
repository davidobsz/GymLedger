using GymLedger.Domains.BaseCommands;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Commands
{
    /// <summary>Asks someone to be your friend, by their exact username.</summary>
    public class SendFriendRequestCommand : ICommand<DataCommandResponse>
    {
        public SendFriendRequestView View { get; set; }
        public User UserIdentity { get; set; }

        public SendFriendRequestCommand(SendFriendRequestView view, HttpContextBase context)
        {
            this.View = view;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (View == null || string.IsNullOrWhiteSpace(View.Username)) throw new Exception("Enter your friend's username");
            if (View.Username.Trim().Length > 100) throw new Exception("That username is too long");
        }
    }

    /// <summary>Accepts or declines a request someone sent you.</summary>
    public class RespondFriendRequestCommand : ICommand<DataCommandResponse>
    {
        public string UniqueId { get; set; }
        public bool Accept { get; set; }
        public User UserIdentity { get; set; }

        public RespondFriendRequestCommand(string uniqueId, bool accept, HttpContextBase context)
        {
            this.UniqueId = uniqueId;
            this.Accept = accept;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (string.IsNullOrEmpty(UniqueId)) throw new Exception("Friend request not found");
        }
    }

    /// <summary>Removes a friend, or cancels a request you sent.</summary>
    public class RemoveFriendCommand : ICommand<DataCommandResponse>
    {
        public string UniqueId { get; set; }
        public User UserIdentity { get; set; }

        public RemoveFriendCommand(string uniqueId, HttpContextBase context)
        {
            this.UniqueId = uniqueId;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (string.IsNullOrEmpty(UniqueId)) throw new Exception("Friend not found");
        }
    }

    public class SaveFriendSettingsCommand : ICommand<DataCommandResponse>
    {
        public FriendSettingsView View { get; set; }
        public User UserIdentity { get; set; }

        public SaveFriendSettingsCommand(FriendSettingsView view, HttpContextBase context)
        {
            this.View = view ?? new FriendSettingsView();
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
        }
    }

    /// <summary>Blocks someone by username: removes any friendship or request, and stops new requests both ways.</summary>
    public class BlockUserCommand : ICommand<DataCommandResponse>
    {
        public string Username { get; set; }
        public User UserIdentity { get; set; }

        public BlockUserCommand(string username, HttpContextBase context)
        {
            this.Username = username == null ? null : username.Trim();
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (string.IsNullOrEmpty(Username) || Username.Length > 100) throw new Exception("User not found");
        }
    }

    public class UnblockUserCommand : ICommand<DataCommandResponse>
    {
        public string Username { get; set; }
        public User UserIdentity { get; set; }

        public UnblockUserCommand(string username, HttpContextBase context)
        {
            this.Username = username == null ? null : username.Trim();
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (string.IsNullOrEmpty(Username) || Username.Length > 100) throw new Exception("User not found");
        }
    }

    /// <summary>
    /// Leaves, changes or takes back a reaction on a friend's session, or (with a goal id instead)
    /// on a friend's achieved goal.
    /// </summary>
    public class ReactToSessionCommand : ICommand<DataCommandResponse>
    {
        public string SessionId { get; set; }

        /// <summary>Set instead of SessionId for kudos on a goal.</summary>
        public string GoalId { get; set; }

        /// <summary>One of KudosReactions.All, or empty to take your reaction back.</summary>
        public string Reaction { get; set; }
        public User UserIdentity { get; set; }

        public ReactToSessionCommand(string sessionId, string reaction, HttpContextBase context)
            : this(sessionId, null, reaction, context)
        {
        }

        public ReactToSessionCommand(string sessionId, string goalId, string reaction, HttpContextBase context)
        {
            this.SessionId = string.IsNullOrWhiteSpace(sessionId) ? null : sessionId.Trim();
            this.GoalId = string.IsNullOrWhiteSpace(goalId) ? null : goalId.Trim();
            this.Reaction = string.IsNullOrWhiteSpace(reaction) ? null : reaction.Trim().ToLowerInvariant();
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public bool IsGoal { get { return GoalId != null; } }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (SessionId != null && GoalId != null) throw new Exception("Pick a session or a goal");
            if (IsGoal)
            {
                if (GoalId.Length > 64) throw new Exception("Goal not found");
            }
            else if (string.IsNullOrEmpty(SessionId) || SessionId.Length > 64) throw new Exception("Session not found");
            if (Reaction != null && Array.IndexOf(KudosReactions.All, Reaction) < 0) throw new Exception("Pick one of the reactions");
        }
    }

    internal static class FriendRules
    {
        public const int MaxFriends = 50;
        public const int MaxPendingSent = 20;
        public const int MaxBlocked = 200;

        // Friend requests: by account and by IP address. Each try counts, found or not, so the
        // add-friend box can't be used to check long lists of usernames.
        public const int RequestsPerHour = 20;
        public const int RequestsPerDay = 60;
        public const int RequestsPerIpPerHour = 40;

        // Reactions: generous for real use, stops scripts spamming someone's sessions
        public const int ReactionsPerHour = 200;
    }
}
