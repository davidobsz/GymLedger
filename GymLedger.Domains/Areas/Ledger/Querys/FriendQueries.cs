using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Querys
{
    public class GetFriendsQuery : IQuery<FriendsView>
    {
        public User UserIdentity { get; set; }

        public GetFriendsQuery(HttpContextBase httpContext)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
        }
    }

    /// <summary>Recent sessions, PRs, goals and fasts of you and your friends, with kudos.</summary>
    public class GetFriendFeedQuery : IQuery<FriendFeedView>
    {
        public User UserIdentity { get; set; }

        public GetFriendFeedQuery(HttpContextBase httpContext)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
        }
    }

    /// <summary>How many friend requests are waiting for you. Cheap, for the badge in the nav bar.</summary>
    public class GetFriendRequestCountQuery : IQuery<FriendRequestCountView>
    {
        public User UserIdentity { get; set; }

        public GetFriendRequestCountQuery(HttpContextBase httpContext)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
        }
    }
}
