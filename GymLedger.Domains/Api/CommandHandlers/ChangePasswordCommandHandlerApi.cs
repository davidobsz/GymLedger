using GymLedger.Domains.Api.Commands;
using GymLedger.Domains.Account;
using GymLedger.Domains.BaseCommands;

namespace GymLedger.Domains.Api.CommandHandlers
{
    // The checks and the change itself live in PasswordChangeService, shared with the website.

    public class ChangePasswordCommandValidatorApi : ICommandHandler<ChangePasswordCommandApi, ApiDataCommandResponse>
    {
        readonly ICommandHandler<ChangePasswordCommandApi, ApiDataCommandResponse> decorated;
        ChangePasswordCommandApi Command;

        public ChangePasswordCommandValidatorApi(ICommandHandler<ChangePasswordCommandApi, ApiDataCommandResponse> decorated, ChangePasswordCommandApi command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public ApiDataCommandResponse Execute()
        {
            Command.ValidateMe();
            PasswordChangeService.VerifyCanChange(this.Command.UserIdentity.Username, this.Command.View, "Username or password is incorrect");

            return this.decorated.Execute();
        }
    }

    public class ChangePasswordCommandHandlerApi : ICommandHandler<ChangePasswordCommandApi, ApiDataCommandResponse>
    {
        readonly ICommandHandler<ChangePasswordCommandApi, ApiDataCommandResponse> decorated;
        ChangePasswordCommandApi Command;

        public ChangePasswordCommandHandlerApi(ICommandHandler<ChangePasswordCommandApi, ApiDataCommandResponse> decorated, ChangePasswordCommandApi command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public ApiDataCommandResponse Execute()
        {
            PasswordChangeService.Change(this.Command.UserIdentity.Username, this.Command.View.NewPassword);

            var response = new ApiDataCommandResponse();

            response.Success = true;
            response.Message = "Password Changed Successfully";

            return response;
        }
    }
}
