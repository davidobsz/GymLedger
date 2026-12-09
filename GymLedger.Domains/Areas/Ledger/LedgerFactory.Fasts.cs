using GymLedger.Domains.Areas.Ledger.CommandHandlers;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.Areas.Ledger.QueryHandlers;
using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Domains.BaseCommands;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Views.Areas.Ledger;

namespace GymLedger.Domains.Areas.Ledger
{
    public static partial class LedgerFactory
    {
        public static ICommandHandler<AddFastCommand, DataCommandResponse> AddFastCommandHandler(AddFastCommand command)
        {
            return new AddFastCommandValidator(new AddFastCommandHandler(null, command), command);
        }

        public static ICommandHandler<EditFastCommand, DataCommandResponse> EditFastCommandHandler(EditFastCommand command)
        {
            return new EditFastCommandValidator(new EditFastCommandHandler(null, command), command);
        }

        public static ICommandHandler<EndFastCommand, DataCommandResponse> EndFastCommandHandler(EndFastCommand command)
        {
            return new EndFastCommandValidator(new EndFastCommandHandler(null, command), command);
        }

        public static ICommandHandler<DeleteFastCommand, DataCommandResponse> DeleteFastCommandHandler(DeleteFastCommand command)
        {
            return new DeleteFastCommandValidator(new DeleteFastCommandHandler(null, command), command);
        }

        public static IQueryHandler<GetFastsQuery, GetFastsView> GetFastsQueryHandler(GetFastsQuery query)
        {
            return new GetFastsQueryValidator(new GetFastsQueryHandler(query), query);
        }

        public static IQueryHandler<GetFastQuery, FastView> GetFastQueryHandler(GetFastQuery query)
        {
            return new GetFastQueryValidator(new GetFastQueryHandler(query), query);
        }
    }
}
