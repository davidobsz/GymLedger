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
        public static ICommandHandler<AddGoalCommand, DataCommandResponse> AddGoalCommandHandler(AddGoalCommand command)
        {
            return new AddGoalCommandValidator(new AddGoalCommandHandler(null, command), command);
        }

        public static ICommandHandler<EditGoalCommand, DataCommandResponse> EditGoalCommandHandler(EditGoalCommand command)
        {
            return new EditGoalCommandValidator(new EditGoalCommandHandler(null, command), command);
        }

        public static ICommandHandler<DeleteGoalCommand, DataCommandResponse> DeleteGoalCommandHandler(DeleteGoalCommand command)
        {
            return new DeleteGoalCommandValidator(new DeleteGoalCommandHandler(null, command), command);
        }

        public static IQueryHandler<GetGoalsQuery, GetGoalsView> GetGoalsQueryHandler(GetGoalsQuery query)
        {
            return new GetGoalsQueryValidator(new GetGoalsQueryHandler(query), query);
        }

        public static IQueryHandler<GetGoalQuery, GoalView> GetGoalQueryHandler(GetGoalQuery query)
        {
            return new GetGoalQueryValidator(new GetGoalQueryHandler(query), query);
        }
    }
}
