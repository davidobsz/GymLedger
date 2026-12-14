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
        public static ICommandHandler<SaveMyStatsCommand, DataCommandResponse> SaveMyStatsCommandHandler(SaveMyStatsCommand command)
        {
            return new SaveMyStatsCommandValidator(new SaveMyStatsCommandHandler(null, command), command);
        }

        public static IQueryHandler<GetMyStatsQuery, MyStatsView> GetMyStatsQueryHandler(GetMyStatsQuery query)
        {
            return new GetMyStatsQueryValidator(new GetMyStatsQueryHandler(query), query);
        }
    }
}
