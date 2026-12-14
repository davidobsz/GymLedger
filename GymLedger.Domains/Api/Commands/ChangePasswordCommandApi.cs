using GymLedger.Domains.BaseCommands;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Profile;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace GymLedger.Domains.Api.Commands
{
    public class ChangePasswordCommandApi : ICommand<ApiDataCommandResponse>
    {
        public ChangePasswordView View { get; set; }
        public User UserIdentity { get; set; }

        public ChangePasswordCommandApi(string token, ChangePasswordView view)
        {
            this.UserIdentity = GymLedger.Helpers.JwtAuth.JwtTokenHelper.GetUserFromToken(token);
            this.View = view;
        }

        public void ValidateMe()
        {
            // Same rules as the API/website: see PasswordChangeService
            GymLedger.Domains.Account.PasswordChangeService.ValidateInput(View);
        }
    }
}
