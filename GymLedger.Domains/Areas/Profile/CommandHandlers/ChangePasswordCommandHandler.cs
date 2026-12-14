using GymLedger.Domains.Areas.Profile.Commands;
using GymLedger.Domains.Account;
using GymLedger.Domains.BaseCommands;
using GymLedger.Helpers.PasswordHelper;

namespace GymLedger.Domains.Areas.Profile.CommandHandlers
{
    // The checks and the change itself live in PasswordChangeService, shared with the API.

    public class ChangePasswordCommandValidator : ICommandHandler<ChangePasswordCommand, DataCommandResponse>
    {
        readonly ICommandHandler<ChangePasswordCommand, DataCommandResponse> decorated;
        ChangePasswordCommand Command;

        public ChangePasswordCommandValidator(ICommandHandler<ChangePasswordCommand, DataCommandResponse> decorated, ChangePasswordCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            PasswordChangeService.VerifyCanChange(this.Command.UserIdentity.Username, this.Command.View, "Your current password is incorrect");

            return this.decorated.Execute();
        }
    }

    public class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand, DataCommandResponse>
    {
        readonly ICommandHandler<ChangePasswordCommand, DataCommandResponse> decorated;
        ChangePasswordCommand Command;

        public ChangePasswordCommandHandler(ICommandHandler<ChangePasswordCommand, DataCommandResponse> decorated, ChangePasswordCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            var user = PasswordChangeService.Change(this.Command.UserIdentity.Username, this.Command.View.NewPassword);

            var response = new DataCommandResponse();

            response.Success = true;
            // The new hash changes the security stamp, which signs out every other browser and app.
            // Re-issue this browser's cookie with the new stamp so you stay signed in here
            // (it used to log you out straight after a successful change).
            response.Message = "Password changed. You've been signed out on your other devices.";
            Helpers.CookieAuth.AuthCookieHelper.CreateAuthCookie(user.Username, PasswordHelper.GetSecurityStamp(user.Password, user.SecurityVersion), true);

            return response;
        }
    }
}
