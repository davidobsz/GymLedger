using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Querys
{
    public class GetSessionsQuery : IQuery<GetSessionView>
    {
        /// <summary>Largest page the sessions tables can ask for.</summary>
        public const int MaxPageSize = 500;

        public User UserIdentity { get; set; }

        public string UniqueId { get; set; }

        /// <summary>Rows to skip. Only used when Limit is set.</summary>
        public int Offset { get; set; }

        /// <summary>Page size. Null returns every session (the dashboard still works out its stats from all of them).</summary>
        public int? Limit { get; set; }

        /// <summary>Matches exercise names.</summary>
        public string Search { get; set; }

        /// <summary>Table column to sort by: DateAsString (default), Exercise, NumOfSets, TopSet, Volume or DateAddedAsString.</summary>
        public string Sort { get; set; }

        /// <summary>"asc" or "desc" (default).</summary>
        public string Order { get; set; }

        public GetSessionsQuery(HttpContextBase httpContext, string uniqueId)
        { 
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
            this.UniqueId = uniqueId;
        }

        public void ValidateMe()
        {
            if (Offset < 0) Offset = 0;
            if (Limit.HasValue && Limit.Value <= 0) Limit = null;
            if (Limit.HasValue && Limit.Value > MaxPageSize) Limit = MaxPageSize;
            if (Search != null)
            {
                Search = Search.Trim();
                if (Search.Length > 100) Search = Search.Substring(0, 100);
            }
        }
    }
}
