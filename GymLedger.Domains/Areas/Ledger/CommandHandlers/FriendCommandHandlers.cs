using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.BaseCommands;
using GymLedger.Helpers.RateLimiting;
using GymLedger.Models.Models;
using System;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    // -----------------------------------------------------------------------
    // Send a request
    // -----------------------------------------------------------------------
    public class SendFriendRequestCommandValidator : ICommandHandler<SendFriendRequestCommand, DataCommandResponse>
    {
        readonly ICommandHandler<SendFriendRequestCommand, DataCommandResponse> decorated;
        SendFriendRequestCommand Command;

        public SendFriendRequestCommandValidator(ICommandHandler<SendFriendRequestCommand, DataCommandResponse> decorated, SendFriendRequestCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            return this.decorated.Execute();
        }
    }

    public class SendFriendRequestCommandHandler : ICommandHandler<SendFriendRequestCommand, DataCommandResponse>
    {
        SendFriendRequestCommand Command;

        public SendFriendRequestCommandHandler(ICommandHandler<SendFriendRequestCommand, DataCommandResponse> decorated, SendFriendRequestCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var me = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                if (me == null) throw new Exception("Please log in again");

                // Every try counts, whether the username exists or not, so this box can't be used to
                // test long lists of usernames
                TimeSpan wait;
                if (!RateLimiter.TryHit("friend-request-ip:" + ClientIp.Current(), FriendRules.RequestsPerIpPerHour, TimeSpan.FromHours(1), out wait) ||
                    !RateLimiter.TryHit("friend-request-day:" + me.Id, FriendRules.RequestsPerDay, TimeSpan.FromDays(1), out wait) ||
                    !RateLimiter.TryHit("friend-request-hour:" + me.Id, FriendRules.RequestsPerHour, TimeSpan.FromHours(1), out wait))
                {
                    throw new Exception("You've sent a lot of friend requests. Please wait " + RateLimiter.Describe(wait) + " before sending more.");
                }

                var name = this.Command.View.Username.Trim();
                var notFound = "No one is using the username \"" + name + "\". Check the spelling with your friend.";
                var other = db.Users.FirstOrDefault(u => u.Username == name); // SQL Server compares case-insensitively
                if (other == null) throw new Exception(notFound);
                if (other.Id == me.Id) throw new Exception("That's you! Add a friend's username instead.");

                if (db.BlockedUsers.Any(b => b.BlockerId == me.Id && b.BlockedId == other.Id))
                {
                    throw new Exception("You've blocked " + other.Username + ". Unblock them on the Friends page first.");
                }

                // Someone who blocked you looks exactly like a username that doesn't exist
                if (db.BlockedUsers.Any(b => b.BlockerId == other.Id && b.BlockedId == me.Id)) throw new Exception(notFound);

                var existing = db.Friendships.FirstOrDefault(f =>
                    (f.RequesterId == me.Id && f.AddresseeId == other.Id) ||
                    (f.RequesterId == other.Id && f.AddresseeId == me.Id));

                var now = DateTime.UtcNow;

                if (existing != null)
                {
                    if (existing.Status == FriendshipStatus.Accepted) throw new Exception("You and " + other.Username + " are already friends");
                    if (existing.RequesterId == me.Id) throw new Exception("You've already sent " + other.Username + " a request. It's waiting for them to accept.");

                    // They already asked you, so asking them back means yes
                    existing.Status = FriendshipStatus.Accepted;
                    existing.AcceptedDate = now;
                    existing.DateModified = now;
                    db.SaveChanges();
                    return new DataCommandResponse { Success = true, Message = "You and " + other.Username + " are now friends" };
                }

                int friends = db.Friendships.Count(f => f.Status == FriendshipStatus.Accepted && (f.RequesterId == me.Id || f.AddresseeId == me.Id));
                if (friends >= FriendRules.MaxFriends) throw new Exception("You can have up to " + FriendRules.MaxFriends + " friends");

                int pending = db.Friendships.Count(f => f.Status == FriendshipStatus.Pending && f.RequesterId == me.Id);
                if (pending >= FriendRules.MaxPendingSent) throw new Exception("You have " + pending + " requests waiting. Cancel some before sending more.");

                db.Friendships.Add(new Friendship
                {
                    UniqueId = Guid.NewGuid().ToString("N"),
                    RequesterId = me.Id,
                    AddresseeId = other.Id,
                    Status = FriendshipStatus.Pending,
                    DateAdded = now,
                    DateModified = now,
                });
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = "Friend request sent to " + other.Username };
            }
        }
    }

    // -----------------------------------------------------------------------
    // Accept or decline
    // -----------------------------------------------------------------------
    public class RespondFriendRequestCommandValidator : ICommandHandler<RespondFriendRequestCommand, DataCommandResponse>
    {
        readonly ICommandHandler<RespondFriendRequestCommand, DataCommandResponse> decorated;
        RespondFriendRequestCommand Command;

        public RespondFriendRequestCommandValidator(ICommandHandler<RespondFriendRequestCommand, DataCommandResponse> decorated, RespondFriendRequestCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            return this.decorated.Execute();
        }
    }

    public class RespondFriendRequestCommandHandler : ICommandHandler<RespondFriendRequestCommand, DataCommandResponse>
    {
        RespondFriendRequestCommand Command;

        public RespondFriendRequestCommandHandler(ICommandHandler<RespondFriendRequestCommand, DataCommandResponse> decorated, RespondFriendRequestCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var me = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);

                // Only the person a request was sent to can answer it
                var request = me == null ? null : db.Friendships.SingleOrDefault(f =>
                    f.UniqueId == this.Command.UniqueId && f.AddresseeId == me.Id && f.Status == FriendshipStatus.Pending);
                if (request == null) throw new Exception("Friend request not found");

                var from = db.Users.Where(u => u.Id == request.RequesterId).Select(u => u.Username).FirstOrDefault() ?? "them";

                if (!this.Command.Accept)
                {
                    db.Friendships.Remove(request);
                    db.SaveChanges();
                    return new DataCommandResponse { Success = true, Message = "Request declined" };
                }

                int friends = db.Friendships.Count(f => f.Status == FriendshipStatus.Accepted && (f.RequesterId == me.Id || f.AddresseeId == me.Id));
                if (friends >= FriendRules.MaxFriends) throw new Exception("You can have up to " + FriendRules.MaxFriends + " friends");

                var now = DateTime.UtcNow;
                request.Status = FriendshipStatus.Accepted;
                request.AcceptedDate = now;
                request.DateModified = now;
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = "You and " + from + " are now friends" };
            }
        }
    }

    // -----------------------------------------------------------------------
    // Remove a friend / cancel a sent request
    // -----------------------------------------------------------------------
    public class RemoveFriendCommandValidator : ICommandHandler<RemoveFriendCommand, DataCommandResponse>
    {
        readonly ICommandHandler<RemoveFriendCommand, DataCommandResponse> decorated;
        RemoveFriendCommand Command;

        public RemoveFriendCommandValidator(ICommandHandler<RemoveFriendCommand, DataCommandResponse> decorated, RemoveFriendCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            return this.decorated.Execute();
        }
    }

    public class RemoveFriendCommandHandler : ICommandHandler<RemoveFriendCommand, DataCommandResponse>
    {
        RemoveFriendCommand Command;

        public RemoveFriendCommandHandler(ICommandHandler<RemoveFriendCommand, DataCommandResponse> decorated, RemoveFriendCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var me = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                var row = me == null ? null : db.Friendships.SingleOrDefault(f =>
                    f.UniqueId == this.Command.UniqueId && (f.RequesterId == me.Id || f.AddresseeId == me.Id));
                if (row == null) throw new Exception("Friend not found");

                bool wasFriend = row.Status == FriendshipStatus.Accepted;
                db.Friendships.Remove(row);
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = wasFriend ? "Friend removed" : "Request cancelled" };
            }
        }
    }

    // -----------------------------------------------------------------------
    // Block / unblock
    // -----------------------------------------------------------------------
    public class BlockUserCommandValidator : ICommandHandler<BlockUserCommand, DataCommandResponse>
    {
        readonly ICommandHandler<BlockUserCommand, DataCommandResponse> decorated;
        BlockUserCommand Command;

        public BlockUserCommandValidator(ICommandHandler<BlockUserCommand, DataCommandResponse> decorated, BlockUserCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            return this.decorated.Execute();
        }
    }

    public class BlockUserCommandHandler : ICommandHandler<BlockUserCommand, DataCommandResponse>
    {
        BlockUserCommand Command;

        public BlockUserCommandHandler(ICommandHandler<BlockUserCommand, DataCommandResponse> decorated, BlockUserCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var me = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                if (me == null) throw new UnauthorizedAccessException("Please log in again");

                var other = db.Users.FirstOrDefault(u => u.Username == this.Command.Username);
                if (other == null) throw new Exception("User not found");
                if (other.Id == me.Id) throw new Exception("You can't block yourself");

                var now = DateTime.UtcNow;

                // Whatever was between you goes: friendship, or a request either way
                db.Friendships.RemoveRange(db.Friendships.Where(f =>
                    (f.RequesterId == me.Id && f.AddresseeId == other.Id) ||
                    (f.RequesterId == other.Id && f.AddresseeId == me.Id)));

                if (!db.BlockedUsers.Any(b => b.BlockerId == me.Id && b.BlockedId == other.Id))
                {
                    if (db.BlockedUsers.Count(b => b.BlockerId == me.Id) >= FriendRules.MaxBlocked)
                    {
                        throw new Exception("You can block up to " + FriendRules.MaxBlocked + " people");
                    }
                    db.BlockedUsers.Add(new BlockedUser { BlockerId = me.Id, BlockedId = other.Id, DateAdded = now, DateModified = now });
                }

                db.SaveChanges();
                return new DataCommandResponse { Success = true, Message = other.Username + " is blocked. They can't send you friend requests or see your activity." };
            }
        }
    }

    public class UnblockUserCommandValidator : ICommandHandler<UnblockUserCommand, DataCommandResponse>
    {
        readonly ICommandHandler<UnblockUserCommand, DataCommandResponse> decorated;
        UnblockUserCommand Command;

        public UnblockUserCommandValidator(ICommandHandler<UnblockUserCommand, DataCommandResponse> decorated, UnblockUserCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            return this.decorated.Execute();
        }
    }

    public class UnblockUserCommandHandler : ICommandHandler<UnblockUserCommand, DataCommandResponse>
    {
        UnblockUserCommand Command;

        public UnblockUserCommandHandler(ICommandHandler<UnblockUserCommand, DataCommandResponse> decorated, UnblockUserCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var me = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                if (me == null) throw new UnauthorizedAccessException("Please log in again");

                var other = db.Users.FirstOrDefault(u => u.Username == this.Command.Username);
                var row = other == null ? null : db.BlockedUsers.FirstOrDefault(b => b.BlockerId == me.Id && b.BlockedId == other.Id);
                if (row == null) throw new Exception("That user isn't blocked");

                db.BlockedUsers.Remove(row);
                db.SaveChanges();
                return new DataCommandResponse { Success = true, Message = other.Username + " is unblocked. You can add each other as friends again." };
            }
        }
    }

    // -----------------------------------------------------------------------
    // Kudos on a friend's session
    // -----------------------------------------------------------------------
    public class ReactToSessionCommandValidator : ICommandHandler<ReactToSessionCommand, DataCommandResponse>
    {
        readonly ICommandHandler<ReactToSessionCommand, DataCommandResponse> decorated;
        ReactToSessionCommand Command;

        public ReactToSessionCommandValidator(ICommandHandler<ReactToSessionCommand, DataCommandResponse> decorated, ReactToSessionCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            return this.decorated.Execute();
        }
    }

    public class ReactToSessionCommandHandler : ICommandHandler<ReactToSessionCommand, DataCommandResponse>
    {
        ReactToSessionCommand Command;

        public ReactToSessionCommandHandler(ICommandHandler<ReactToSessionCommand, DataCommandResponse> decorated, ReactToSessionCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var me = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                if (me == null) throw new UnauthorizedAccessException("Please log in again");

                if (this.Command.IsGoal) return ReactToGoal(db, me);

                var session = db.Sessions.AsNoTracking().FirstOrDefault(s => s.UniqueId == this.Command.SessionId);
                if (session != null && session.UserId == me.Id) throw new Exception("You can't give kudos to your own session");

                // Same answer for "doesn't exist" and "not yours to see", so ids can't be probed
                if (session == null || !FriendFeed.CanReactTo(db, me.Id, session)) throw new Exception("Session not found");

                TimeSpan wait;
                if (!RateLimiter.TryHit("kudos:" + me.Id, FriendRules.ReactionsPerHour, TimeSpan.FromHours(1), out wait))
                {
                    throw new Exception("That's a lot of kudos! Please wait " + RateLimiter.Describe(wait) + ".");
                }

                var now = DateTime.UtcNow;
                var existing = db.Kudos.FirstOrDefault(k => k.SessionId == session.Id && k.UserId == me.Id);
                string message;

                if (this.Command.Reaction == null)
                {
                    if (existing != null) db.Kudos.Remove(existing);
                    message = "Kudos removed";
                }
                else if (existing == null)
                {
                    db.Kudos.Add(new Kudos { SessionId = session.Id, UserId = me.Id, Reaction = this.Command.Reaction, DateAdded = now, DateModified = now });
                    message = "Kudos sent";
                }
                else
                {
                    existing.Reaction = this.Command.Reaction;
                    existing.DateModified = now;
                    message = "Kudos updated";
                }

                db.SaveChanges();

                // Fresh numbers for the card that was clicked
                var item = new GymLedger.Views.Areas.Ledger.FeedItemView { SessionId = session.UniqueId };
                FriendFeed.AddKudos(db, me, new System.Collections.Generic.List<GymLedger.Views.Areas.Ledger.FeedItemView> { item },
                    new System.Collections.Generic.Dictionary<string, int> { { session.UniqueId, session.Id } });

                return new DataCommandResponse { Success = true, Message = message, Data = new { item.Kudos, item.MyReaction } };
            }
        }

        DataCommandResponse ReactToGoal(DataContext db, User me)
        {
            var goal = db.Goals.AsNoTracking().FirstOrDefault(g => g.UniqueId == this.Command.GoalId);
            if (goal != null && goal.UserId == me.Id) throw new Exception("You can't give kudos to your own goal");

            // Same answer for "doesn't exist" and "not yours to see", so ids can't be probed
            if (goal == null || !FriendFeed.CanReactTo(db, me.Id, goal)) throw new Exception("Goal not found");

            TimeSpan wait;
            if (!RateLimiter.TryHit("kudos:" + me.Id, FriendRules.ReactionsPerHour, TimeSpan.FromHours(1), out wait))
            {
                throw new Exception("That's a lot of kudos! Please wait " + RateLimiter.Describe(wait) + ".");
            }

            var now = DateTime.UtcNow;
            var existing = db.GoalKudos.FirstOrDefault(k => k.GoalId == goal.Id && k.UserId == me.Id);
            string message;

            if (this.Command.Reaction == null)
            {
                if (existing != null) db.GoalKudos.Remove(existing);
                message = "Kudos removed";
            }
            else if (existing == null)
            {
                db.GoalKudos.Add(new GoalKudos { GoalId = goal.Id, UserId = me.Id, Reaction = this.Command.Reaction, DateAdded = now, DateModified = now });
                message = "Kudos sent";
            }
            else
            {
                existing.Reaction = this.Command.Reaction;
                existing.DateModified = now;
                message = "Kudos updated";
            }

            db.SaveChanges();

            var item = new GymLedger.Views.Areas.Ledger.FeedItemView { GoalId = goal.UniqueId };
            FriendFeed.AddGoalKudos(db, me, new System.Collections.Generic.List<GymLedger.Views.Areas.Ledger.FeedItemView> { item },
                new System.Collections.Generic.Dictionary<string, int> { { goal.UniqueId, goal.Id } });

            return new DataCommandResponse { Success = true, Message = message, Data = new { item.Kudos, item.MyReaction } };
        }
    }

    // -----------------------------------------------------------------------
    // Sharing settings
    // -----------------------------------------------------------------------
    public class SaveFriendSettingsCommandValidator : ICommandHandler<SaveFriendSettingsCommand, DataCommandResponse>
    {
        readonly ICommandHandler<SaveFriendSettingsCommand, DataCommandResponse> decorated;
        SaveFriendSettingsCommand Command;

        public SaveFriendSettingsCommandValidator(ICommandHandler<SaveFriendSettingsCommand, DataCommandResponse> decorated, SaveFriendSettingsCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            return this.decorated.Execute();
        }
    }

    public class SaveFriendSettingsCommandHandler : ICommandHandler<SaveFriendSettingsCommand, DataCommandResponse>
    {
        SaveFriendSettingsCommand Command;

        public SaveFriendSettingsCommandHandler(ICommandHandler<SaveFriendSettingsCommand, DataCommandResponse> decorated, SaveFriendSettingsCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var me = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                if (me == null) throw new Exception("Please log in again");

                var now = DateTime.UtcNow;
                var settings = db.FriendSettings.FirstOrDefault(s => s.UserId == me.Id);
                if (settings == null)
                {
                    settings = new FriendSettings { UserId = me.Id, DateAdded = now };
                    db.FriendSettings.Add(settings);
                }

                var view = this.Command.View;
                settings.ShareActivity = view.ShareActivity;
                settings.ShareStrength = view.ShareStrength;
                settings.ShareGoals = view.ShareGoals;
                settings.ShareBodyweight = view.ShareBodyweight;
                settings.ShareFasting = view.ShareFasting;
                settings.ShareCardio = view.ShareCardio;
                settings.DateModified = now;
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = "Sharing settings saved" };
            }
        }
    }
}
