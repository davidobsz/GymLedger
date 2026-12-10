using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GymLedger.Domains.BaseCommands;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Commands
{
    public class EditSessionCommand : ICommand<DataCommandResponse>
    {
        public EditSessionView View { get; set; }
        public User UserIdentity { get; set; }
        public EditSessionCommand(EditSessionView view, HttpContextBase httpContext)
        {
            this.View = view;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (this.View.UniqueId == null)
            {
                throw new Exception("UniqueId of session not found");
            }
            if (this.View.Sets != null && this.View.Sets.Count > 50)
            {
                throw new Exception("A session can have up to 50 sets");
            }
            if (!this.View.Date.HasValue)
            {
                throw new Exception("Pick the date of the session");
            }
            if (this.View.Sets != null)
            {
                SessionRules.CheckSetNumbers(this.View.Sets.Where(s => s != null).Select(s => s.SetNumber));
            }
        }
    }

    public static class SessionRules
    {
        /// <summary>
        /// Set numbers identify sets when a session is edited, so two sets with the same number
        /// would overwrite each other on the next save.
        /// </summary>
        public static void CheckSetNumbers(IEnumerable<int> setNumbers)
        {
            var numbers = setNumbers.ToList();
            if (numbers.Any(n => n < 1))
            {
                throw new Exception("Set numbers start at 1");
            }
            var duplicate = numbers.GroupBy(n => n).FirstOrDefault(g => g.Count() > 1);
            if (duplicate != null)
            {
                throw new Exception("Set " + duplicate.Key + " appears twice. Give each set its own number.");
            }
        }
    }
}

