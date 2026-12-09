using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.BaseCommands;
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

                var name = this.Command.View.Username.Trim();
                var other = db.Users.FirstOrDefault(u => u.Username == name); // SQL Server compares case-insensitively
                if (other == null) throw new Exception("No one is using the username \"" + name + "\". Check the spelling with your friend.");
                if (other.Id == me.Id) throw new Exception("That's you! Add a friend's username instead.");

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
                settings.DateModified = now;
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = "Sharing settings saved" };
            }
        }
    }
}
