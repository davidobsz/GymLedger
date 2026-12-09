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

    internal static class FriendRules
    {
        public const int MaxFriends = 50;
        public const int MaxPendingSent = 20;
    }
}
