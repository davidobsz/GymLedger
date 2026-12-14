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
        public static ICommandHandler<AddCardioCommand, DataCommandResponse> AddCardioCommandHandler(AddCardioCommand command)
        {
            return new AddCardioCommandValidator(new AddCardioCommandHandler(null, command), command);
        }

        public static ICommandHandler<EditCardioCommand, DataCommandResponse> EditCardioCommandHandler(EditCardioCommand command)
        {
            return new EditCardioCommandValidator(new EditCardioCommandHandler(null, command), command);
        }

        public static ICommandHandler<DeleteCardioCommand, DataCommandResponse> DeleteCardioCommandHandler(DeleteCardioCommand command)
        {
            return new DeleteCardioCommandValidator(new DeleteCardioCommandHandler(null, command), command);
        }

        public static IQueryHandler<GetCardioOverviewQuery, CardioOverviewView> GetCardioOverviewQueryHandler(GetCardioOverviewQuery query)
        {
            return new GetCardioOverviewQueryValidator(new GetCardioOverviewQueryHandler(query), query);
        }

        public static IQueryHandler<GetCardioQuery, CardioDetailView> GetCardioQueryHandler(GetCardioQuery query)
        {
            return new GetCardioQueryValidator(new GetCardioQueryHandler(query), query);
        }
    }
}
