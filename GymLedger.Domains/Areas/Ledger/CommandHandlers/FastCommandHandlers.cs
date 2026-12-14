using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.BaseCommands;
using GymLedger.Models.Models;
using System;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    // -----------------------------------------------------------------------
    // Add
    // -----------------------------------------------------------------------
    public class AddFastCommandValidator : ICommandHandler<AddFastCommand, DataCommandResponse>
    {
        readonly ICommandHandler<AddFastCommand, DataCommandResponse> decorated;
        AddFastCommand Command;

        public AddFastCommandValidator(ICommandHandler<AddFastCommand, DataCommandResponse> decorated, AddFastCommand command)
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

    public class AddFastCommandHandler : ICommandHandler<AddFastCommand, DataCommandResponse>
    {
        AddFastCommand Command;

        public AddFastCommandHandler(ICommandHandler<AddFastCommand, DataCommandResponse> decorated, AddFastCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                if (user == null) throw new Exception("Please log in again");

                int running = db.Fasts.Count(f => f.UserId == user.Id && f.EndTime == null);
                if (running >= FastCommandRules.MaxRunningFasts)
                {
                    throw new Exception("You already have " + running + " fasts running. End one before starting another.");
                }

                var view = this.Command.View;
                var now = DateTime.UtcNow;
                var start = FastCommandRules.ParseUtc(view.StartTimeUtc, "Start time") ?? now;

                db.Fasts.Add(new Fast
                {
                    UniqueId = Guid.NewGuid().ToString("N"),
                    UserId = user.Id,
                    Name = string.IsNullOrWhiteSpace(view.Name) ? null : view.Name.Trim(),
                    TargetHours = view.TargetHours,
                    StartTime = start > now ? now : start,
                    DateAdded = now,
                    DateModified = now,
                });
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = "Fast started" };
            }
        }
    }

    // -----------------------------------------------------------------------
    // Edit
    // -----------------------------------------------------------------------
    public class EditFastCommandValidator : ICommandHandler<EditFastCommand, DataCommandResponse>
    {
        readonly ICommandHandler<EditFastCommand, DataCommandResponse> decorated;
        EditFastCommand Command;

        public EditFastCommandValidator(ICommandHandler<EditFastCommand, DataCommandResponse> decorated, EditFastCommand command)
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

    public class EditFastCommandHandler : ICommandHandler<EditFastCommand, DataCommandResponse>
    {
        EditFastCommand Command;

        public EditFastCommandHandler(ICommandHandler<EditFastCommand, DataCommandResponse> decorated, EditFastCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                var fast = user == null ? null : db.Fasts.SingleOrDefault(f => f.UniqueId == this.Command.View.UniqueId && f.UserId == user.Id);
                if (fast == null) throw new Exception("Fast not found");

                var view = this.Command.View;
                var start = FastCommandRules.ParseUtc(view.StartTimeUtc, "Start time").Value;

                fast.Name = string.IsNullOrWhiteSpace(view.Name) ? null : view.Name.Trim();
                fast.TargetHours = view.TargetHours;
                fast.StartTime = start;

                // The end time can only be changed on a fast that has already ended
                if (fast.EndTime.HasValue)
                {
                    var end = FastCommandRules.ParseUtc(view.EndTimeUtc, "End time");
                    if (end.HasValue) fast.EndTime = end.Value;
                    if (fast.EndTime.Value <= fast.StartTime) throw new Exception("The end time has to be after the start time");
                }

                fast.DateModified = DateTime.UtcNow;
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = "Fast updated" };
            }
        }
    }

    // -----------------------------------------------------------------------
    // End
    // -----------------------------------------------------------------------
    public class EndFastCommandValidator : ICommandHandler<EndFastCommand, DataCommandResponse>
    {
        readonly ICommandHandler<EndFastCommand, DataCommandResponse> decorated;
        EndFastCommand Command;

        public EndFastCommandValidator(ICommandHandler<EndFastCommand, DataCommandResponse> decorated, EndFastCommand command)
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

    public class EndFastCommandHandler : ICommandHandler<EndFastCommand, DataCommandResponse>
    {
        EndFastCommand Command;

        public EndFastCommandHandler(ICommandHandler<EndFastCommand, DataCommandResponse> decorated, EndFastCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                var fast = user == null ? null : db.Fasts.SingleOrDefault(f => f.UniqueId == this.Command.UniqueId && f.UserId == user.Id);
                if (fast == null) throw new Exception("Fast not found");
                if (fast.EndTime.HasValue) throw new Exception("This fast has already ended");

                var now = DateTime.UtcNow;
                fast.EndTime = now > fast.StartTime ? now : fast.StartTime.AddSeconds(1);
                fast.DateModified = now;
                db.SaveChanges();

                var hours = (fast.EndTime.Value - fast.StartTime).TotalHours;
                string message = hours >= fast.TargetHours
                    ? "Fast complete, nice work!"
                    : "Fast ended after " + FastText.Duration(fast.EndTime.Value - fast.StartTime);

                return new DataCommandResponse { Success = true, Message = message };
            }
        }
    }

    // -----------------------------------------------------------------------
    // Delete
    // -----------------------------------------------------------------------
    public class DeleteFastCommandValidator : ICommandHandler<DeleteFastCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteFastCommand, DataCommandResponse> decorated;
        DeleteFastCommand Command;

        public DeleteFastCommandValidator(ICommandHandler<DeleteFastCommand, DataCommandResponse> decorated, DeleteFastCommand command)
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

    public class DeleteFastCommandHandler : ICommandHandler<DeleteFastCommand, DataCommandResponse>
    {
        DeleteFastCommand Command;

        public DeleteFastCommandHandler(ICommandHandler<DeleteFastCommand, DataCommandResponse> decorated, DeleteFastCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                var fast = user == null ? null : db.Fasts.SingleOrDefault(f => f.UniqueId == this.Command.UniqueId && f.UserId == user.Id);
                if (fast == null) throw new Exception("Fast not found");

                db.Fasts.Remove(fast);
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = "Fast deleted" };
            }
        }
    }

    internal static class FastText
    {
        /// <summary>"16h 05m", or "45m" under an hour.</summary>
        public static string Duration(TimeSpan span)
        {
            int hours = (int)Math.Floor(span.TotalHours);
            return hours > 0 ? hours + "h " + span.Minutes.ToString("00") + "m" : span.Minutes + "m";
        }
    }
}
