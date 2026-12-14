using GymLedger.Domains.BaseCommands;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Profile;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Windows.Input;

namespace GymLedger.Domains.Areas.Profile.Commands
{
    public class ChangePasswordCommand: ICommand<DataCommandResponse>
    {
        public ChangePasswordView View { get; set; }
        public User UserIdentity { get; set; }

        public ChangePasswordCommand(HttpContextBase httpContext, ChangePasswordView view)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
            this.View = view;
        }

        public void ValidateMe()
        {
            // Same rules as the API/website: see PasswordChangeService
            GymLedger.Domains.Account.PasswordChangeService.ValidateInput(View);
        }
    }
}
