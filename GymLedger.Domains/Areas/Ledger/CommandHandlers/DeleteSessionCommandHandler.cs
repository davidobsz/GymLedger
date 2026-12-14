using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.Areas.Ledger;
using GymLedger.Domains.BaseCommands;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    // Shared with the API: see LedgerDeletes.

    public class DeleteSessionCommandValidator : ICommandHandler<DeleteSessionCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteSessionCommand, DataCommandResponse> decorated;
        DeleteSessionCommand Command;

        public DeleteSessionCommandValidator(ICommandHandler<DeleteSessionCommand, DataCommandResponse> decorated, DeleteSessionCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            LedgerDeletes.EnsureSessionExists(this.Command.View.UniqueId, this.Command.UserIdentity.Username);

            return this.decorated.Execute();
        }
    }

    public class DeleteSessionCommandHandler : ICommandHandler<DeleteSessionCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteSessionCommand, DataCommandResponse> decorated;
        DeleteSessionCommand Command;

        public DeleteSessionCommandHandler(ICommandHandler<DeleteSessionCommand, DataCommandResponse> decorated, DeleteSessionCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            LedgerDeletes.DeleteSession(this.Command.View.UniqueId, this.Command.UserIdentity.Username);

            var response = new DataCommandResponse();

            response.Success = true;
            response.Message = "Session Deleted successfully";

            return response;
        }
    }
}
