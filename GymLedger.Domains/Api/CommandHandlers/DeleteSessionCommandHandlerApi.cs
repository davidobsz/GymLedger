using GymLedger.Domains.Api.Commands;
using GymLedger.Domains.Areas.Ledger;
using GymLedger.Domains.BaseCommands;

namespace GymLedger.Domains.Api.CommandHandlers
{
    // Shared with the website: see LedgerDeletes.

    public class DeleteSessionCommandValidatorApi : ICommandHandler<DeleteSessionCommandApi, ApiDataCommandResponse>
    {
        readonly ICommandHandler<DeleteSessionCommandApi, ApiDataCommandResponse> decorated;
        DeleteSessionCommandApi Command;

        public DeleteSessionCommandValidatorApi(ICommandHandler<DeleteSessionCommandApi, ApiDataCommandResponse> decorated, DeleteSessionCommandApi command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public ApiDataCommandResponse Execute()
        {
            Command.ValidateMe();
            LedgerDeletes.EnsureSessionExists(this.Command.View.UniqueId, this.Command.UserIdentity.Username);

            return this.decorated.Execute();
        }
    }

    public class DeleteSessionCommandHandlerApi : ICommandHandler<DeleteSessionCommandApi, ApiDataCommandResponse>
    {
        readonly ICommandHandler<DeleteSessionCommandApi, ApiDataCommandResponse> decorated;
        DeleteSessionCommandApi Command;

        public DeleteSessionCommandHandlerApi(ICommandHandler<DeleteSessionCommandApi, ApiDataCommandResponse> decorated, DeleteSessionCommandApi command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public ApiDataCommandResponse Execute()
        {
            var session = LedgerDeletes.DeleteSession(this.Command.View.UniqueId, this.Command.UserIdentity.Username);

            var response = new ApiDataCommandResponse();

            response.Success = true;
            response.Message = "Session Deleted successfully";
            response.Data = session;

            return response;
        }
    }
}
