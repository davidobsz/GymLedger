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
        public static ICommandHandler<SendFriendRequestCommand, DataCommandResponse> SendFriendRequestCommandHandler(SendFriendRequestCommand command)
        {
            return new SendFriendRequestCommandValidator(new SendFriendRequestCommandHandler(null, command), command);
        }

        public static ICommandHandler<RespondFriendRequestCommand, DataCommandResponse> RespondFriendRequestCommandHandler(RespondFriendRequestCommand command)
        {
            return new RespondFriendRequestCommandValidator(new RespondFriendRequestCommandHandler(null, command), command);
        }

        public static ICommandHandler<RemoveFriendCommand, DataCommandResponse> RemoveFriendCommandHandler(RemoveFriendCommand command)
        {
            return new RemoveFriendCommandValidator(new RemoveFriendCommandHandler(null, command), command);
        }

        public static ICommandHandler<SaveFriendSettingsCommand, DataCommandResponse> SaveFriendSettingsCommandHandler(SaveFriendSettingsCommand command)
        {
            return new SaveFriendSettingsCommandValidator(new SaveFriendSettingsCommandHandler(null, command), command);
        }

        public static ICommandHandler<BlockUserCommand, DataCommandResponse> BlockUserCommandHandler(BlockUserCommand command)
        {
            return new BlockUserCommandValidator(new BlockUserCommandHandler(null, command), command);
        }

        public static ICommandHandler<UnblockUserCommand, DataCommandResponse> UnblockUserCommandHandler(UnblockUserCommand command)
        {
            return new UnblockUserCommandValidator(new UnblockUserCommandHandler(null, command), command);
        }

        public static ICommandHandler<ReactToSessionCommand, DataCommandResponse> ReactToSessionCommandHandler(ReactToSessionCommand command)
        {
            return new ReactToSessionCommandValidator(new ReactToSessionCommandHandler(null, command), command);
        }

        public static IQueryHandler<GetFriendFeedQuery, FriendFeedView> GetFriendFeedQueryHandler(GetFriendFeedQuery query)
        {
            return new GetFriendFeedQueryValidator(new GetFriendFeedQueryHandler(query), query);
        }

        public static IQueryHandler<GetFriendsQuery, FriendsView> GetFriendsQueryHandler(GetFriendsQuery query)
        {
            return new GetFriendsQueryValidator(new GetFriendsQueryHandler(query), query);
        }

        public static IQueryHandler<GetFriendRequestCountQuery, FriendRequestCountView> GetFriendRequestCountQueryHandler(GetFriendRequestCountQuery query)
        {
            return new GetFriendRequestCountQueryValidator(new GetFriendRequestCountQueryHandler(query), query);
        }
    }
}
