using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Querys
{
    /// <summary>What to try next time for one of your exercises (by name, as the session form picks it).</summary>
    public class GetProgressHintQuery : IQuery<ProgressHintView>
    {
        public User UserIdentity { get; set; }
        public string ExerciseName { get; set; }

        public GetProgressHintQuery(HttpContextBase httpContext, string exerciseName)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
            this.ExerciseName = exerciseName;
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (string.IsNullOrWhiteSpace(ExerciseName)) throw new Exception("Pick an exercise");
        }
    }
}
