using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Querys
{
    public class GetFastsQuery : IQuery<GetFastsView>
    {
        public User UserIdentity { get; set; }

        public GetFastsQuery(HttpContextBase httpContext)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
        }
    }

    public class GetFastQuery : IQuery<FastView>
    {
        public User UserIdentity { get; set; }
        public string UniqueId { get; set; }

        public GetFastQuery(HttpContextBase httpContext, string uniqueId)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
            this.UniqueId = uniqueId;
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (string.IsNullOrEmpty(UniqueId)) throw new Exception("Fast not found");
        }
    }
}
