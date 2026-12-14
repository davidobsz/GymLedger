using GymLedger.Domains.BaseCommands;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Commands
{
    public class AddSessionCommand : ICommand<DataCommandResponse>
    {
        public AddSessionView View { get; set; }
        public User UserIdentity { get; set; }

        public AddSessionCommand(AddSessionView view, HttpContextBase httpContext)
        {
            this.View = view;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }
        public void ValidateMe()
        {
            if (View.Sets == null)
            {
                throw new Exception("You must add at least one set");
            }
            if (View.Sets.Count < 1)
            {
                throw new Exception("You must add at least one set");
            }
            if (View.Sets.Count > 50)
            {
                throw new Exception("A session can have up to 50 sets");
            }
            if (View.ExerciseName == null)
            {
                throw new Exception("Must select an exercise");
            }
            // A missing date used to save a session with no date, which then sorted and charted oddly
            if (!View.Date.HasValue)
            {
                throw new Exception("Pick the date of the session");
            }
            SessionRules.CheckSetNumbers(View.Sets.Where(s => s != null).Select(s => s.SetNumber));
        }
    }
}
