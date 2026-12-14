using GymLedger.Domains.Api.Commands;
using GymLedger.Domains.Areas.Ledger;
using GymLedger.Domains.BaseCommands;

namespace GymLedger.Domains.Api.CommandHandlers
{
    // Shared with the website: see LedgerDeletes.

    public class DeleteOneRepMaxCommandValidatorApi : ICommandHandler<DeleteOneRepMaxCommandApi, ApiDataCommandResponse>
    {
        readonly ICommandHandler<DeleteOneRepMaxCommandApi, ApiDataCommandResponse> decorated;
        DeleteOneRepMaxCommandApi Command;

        public DeleteOneRepMaxCommandValidatorApi(ICommandHandler<DeleteOneRepMaxCommandApi, ApiDataCommandResponse> decorated, DeleteOneRepMaxCommandApi command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public ApiDataCommandResponse Execute()
        {
            Command.ValidateMe();
            LedgerDeletes.EnsureOneRepMaxExists(this.Command.UniqueId, this.Command.UserIdentity.Username);

            return this.decorated.Execute();
        }
    }

    public class DeleteOneRepMaxCommandHandlerApi : ICommandHandler<DeleteOneRepMaxCommandApi, ApiDataCommandResponse>
    {
        readonly ICommandHandler<DeleteOneRepMaxCommandApi, ApiDataCommandResponse> decorated;
        DeleteOneRepMaxCommandApi Command;

        public DeleteOneRepMaxCommandHandlerApi(ICommandHandler<DeleteOneRepMaxCommandApi, ApiDataCommandResponse> decorated, DeleteOneRepMaxCommandApi command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public ApiDataCommandResponse Execute()
        {
            LedgerDeletes.DeleteOneRepMax(this.Command.UniqueId, this.Command.UserIdentity.Username);

            var response = new ApiDataCommandResponse();

            response.Success = true;
            response.Message = "One rep max deleted successfully";

            return response;
        }
    }
}
