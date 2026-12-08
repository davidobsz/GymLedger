using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Querys
{
    public class GetGoalsQuery : IQuery<GetGoalsView>
    {
        public User UserIdentity { get; set; }

        public GetGoalsQuery(HttpContextBase httpContext)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
        }
    }

    public class GetGoalQuery : IQuery<GoalView>
    {
        public User UserIdentity { get; set; }
        public string UniqueId { get; set; }

        public GetGoalQuery(HttpContextBase httpContext, string uniqueId)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
            this.UniqueId = uniqueId;
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (string.IsNullOrEmpty(UniqueId)) throw new Exception("Goal not found");
        }
    }
}
