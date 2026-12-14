using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.Areas.Ledger;
using GymLedger.Domains.BaseCommands;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    // Shared with the API: see LedgerDeletes.

    public class DeleteOneRepMaxCommandValidator : ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse> decorated;
        DeleteOneRepMaxCommand Command;

        public DeleteOneRepMaxCommandValidator(ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse> decorated, DeleteOneRepMaxCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            LedgerDeletes.EnsureOneRepMaxExists(this.Command.UniqueId, this.Command.UserIdentity.Username);

            return this.decorated.Execute();
        }
    }

    public class DeleteOneRepMaxCommandHandler : ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse> decorated;
        DeleteOneRepMaxCommand Command;

        public DeleteOneRepMaxCommandHandler(ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse> decorated, DeleteOneRepMaxCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            LedgerDeletes.DeleteOneRepMax(this.Command.UniqueId, this.Command.UserIdentity.Username);

            var response = new DataCommandResponse();

            response.Success = true;
            response.Message = "One rep max deleted successfully";

            return response;
        }
    }
}
