using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.BaseCommands;
using GymLedger.Models.Models;
using System;
using System.Globalization;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    public class AddGoalCommandValidator : ICommandHandler<AddGoalCommand, DataCommandResponse>
    {
        readonly ICommandHandler<AddGoalCommand, DataCommandResponse> decorated;
        AddGoalCommand Command;

        public AddGoalCommandValidator(ICommandHandler<AddGoalCommand, DataCommandResponse> decorated, AddGoalCommand command)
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

    public class AddGoalCommandHandler : ICommandHandler<AddGoalCommand, DataCommandResponse>
    {
        AddGoalCommand Command;

        public AddGoalCommandHandler(ICommandHandler<AddGoalCommand, DataCommandResponse> decorated, AddGoalCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                if (user == null) throw new Exception("Please log in again");

                var view = this.Command.View;
                var now = DateTime.UtcNow;

                var goal = new Goal
                {
                    UniqueId = Guid.NewGuid().ToString("N"),
                    UserId = user.Id,
                    GoalType = view.GoalType,
                    TargetWeight = Math.Round(view.TargetWeight, 2),
                    TargetDate = view.TargetDate?.Date,
                    DateAdded = now,
                    DateModified = now,
                };

                if (GoalCardio.IsCardio(view.GoalType))
                {
                    var target = this.Command.CardioGoal;
                    goal.CardioType = target.Type;
                    goal.TargetMeters = target.Meters;
                    goal.TargetWeight = target.Value;

                    if (view.GoalType == GoalType.CardioTime)
                    {
                        var best = GoalCardio.BestRealSeconds(CardioStats.LoadRows(db, new System.Collections.Generic.List<int> { user.Id }), target.Type.Value, target.Meters.Value);
                        if (best.HasValue && best.Value <= target.Value + 0.05)
                        {
                            throw new Exception("You've already done this: " + CardioStats.Clock(best.Value) + ". Set a faster time.");
                        }
                    }
                }
                else if (view.GoalType == GoalType.Lift)
                {
                    var exercise = db.Exercises.SingleOrDefault(e => e.Name == view.ExerciseName && e.UserId == user.Id);
                    if (exercise == null) throw new Exception("Choose one of your exercises");

                    goal.ExerciseId = exercise.Id;
                    goal.TargetSets = view.TargetSets;
                    goal.TargetReps = view.TargetReps;

                    // Where you are today, so the progress bar starts from your current best
                    var lifts = GoalTrainingData.Load(db, user.Id).QualifyingLifts(exercise.Id, view.TargetSets, view.TargetReps);
                    if (lifts.Count > 0)
                    {
                        var best = lifts.OrderByDescending(l => l.Value).First();
                        if (best.Value >= goal.TargetWeight)
                        {
                            throw new Exception($"You've already done this: {best.Value.ToString("0.##", CultureInfo.InvariantCulture)} kg on {best.Key.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("en-GB"))}. Set a higher target.");
                        }
                        goal.StartValue = best.Value;
                    }
                }
                else
                {
                    goal.StartValue = Math.Round(view.StartValue.Value, 2);
                    goal.CurrentValue = goal.StartValue;
                    goal.CurrentValueDate = now;

                    // Today's weight is a weigh-in: keep My Stats (and other bodyweight goals) in step
                    BodyStats.RecordWeight(db, user.Id, goal.StartValue.Value, now);
                }

                db.Goals.Add(goal);
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = "Goal added" };
            }
        }
    }

    public class EditGoalCommandValidator : ICommandHandler<EditGoalCommand, DataCommandResponse>
    {
        readonly ICommandHandler<EditGoalCommand, DataCommandResponse> decorated;
        EditGoalCommand Command;

        public EditGoalCommandValidator(ICommandHandler<EditGoalCommand, DataCommandResponse> decorated, EditGoalCommand command)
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

    public class EditGoalCommandHandler : ICommandHandler<EditGoalCommand, DataCommandResponse>
    {
        EditGoalCommand Command;

        public EditGoalCommandHandler(ICommandHandler<EditGoalCommand, DataCommandResponse> decorated, EditGoalCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                var view = this.Command.View;
                var goal = user == null ? null : db.Goals.SingleOrDefault(g => g.UniqueId == view.UniqueId && g.UserId == user.Id);
                if (goal == null) throw new Exception("Goal not found");

                var now = DateTime.UtcNow;
                string message = "Goal updated";

                if (GoalCardio.IsCardio(goal.GoalType))
                {
                    var target = GoalCommandRules.CheckCardio(goal.GoalType, goal.CardioType.HasValue ? goal.CardioType.Value.ToString() : null,
                        goal.TargetMeters, view.TargetWeight, view.TargetTimeHours, view.TargetTimeMinutes, view.TargetTimeSeconds);
                    goal.TargetWeight = target.Value;
                    goal.TargetDate = GoalCardio.IsHabit(goal.GoalType) ? null : view.TargetDate?.Date;
                    goal.DateModified = now;
                    db.SaveChanges();
                    return new DataCommandResponse { Success = true, Message = message };
                }

                if (goal.GoalType == GoalType.Lift)
                {
                    GoalCommandRules.ValidateLift(view.TargetWeight, view.TargetSets, view.TargetReps);
                    goal.TargetSets = view.TargetSets;
                    goal.TargetReps = view.TargetReps;
                }
                else
                {
                    GoalCommandRules.ValidateBodyweight(view.TargetWeight, "Target weight");

                    if (view.CurrentValue.HasValue)
                    {
                        goal.CurrentValue = Math.Round(view.CurrentValue.Value, 2);
                        goal.CurrentValueDate = now;
                        message = "Weigh-in saved";

                        // Also your bodyweight in My Stats, and your other bodyweight goals
                        BodyStats.RecordWeight(db, user.Id, goal.CurrentValue.Value, now, goal.Id);
                    }
                }

                double newTarget = Math.Round(view.TargetWeight, 2);
                bool targetChanged = Math.Abs(newTarget - goal.TargetWeight) > 0.001;
                goal.TargetWeight = newTarget;
                goal.TargetDate = view.TargetDate?.Date;
                goal.DateModified = now;

                // Bodyweight goals are achieved by a weigh-in; lift goals are worked out from sessions when shown
                if (goal.GoalType == GoalType.Bodyweight)
                {
                    bool reached = goal.CurrentValue.HasValue && GoalProgress.BodyweightReached(goal, goal.CurrentValue.Value);
                    if (reached && !goal.AchievedDate.HasValue)
                    {
                        goal.AchievedDate = now;
                        message = "Goal achieved, nice work!";
                    }
                    else if (!reached && targetChanged)
                    {
                        // Only a new target re-opens an achieved goal. A later weigh-in above the target
                        // (normal day-to-day swings) used to un-achieve it, which also pulled the
                        // achievement and its kudos out of your friends' feed.
                        goal.AchievedDate = null;
                    }
                }

                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = message };
            }
        }
    }

    public class DeleteGoalCommandValidator : ICommandHandler<DeleteGoalCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteGoalCommand, DataCommandResponse> decorated;
        DeleteGoalCommand Command;

        public DeleteGoalCommandValidator(ICommandHandler<DeleteGoalCommand, DataCommandResponse> decorated, DeleteGoalCommand command)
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

    public class DeleteGoalCommandHandler : ICommandHandler<DeleteGoalCommand, DataCommandResponse>
    {
        DeleteGoalCommand Command;

        public DeleteGoalCommandHandler(ICommandHandler<DeleteGoalCommand, DataCommandResponse> decorated, DeleteGoalCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                var goal = user == null ? null : db.Goals.SingleOrDefault(g => g.UniqueId == this.Command.UniqueId && g.UserId == user.Id);
                if (goal == null) throw new Exception("Goal not found");

                db.Goals.Remove(goal);
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = "Goal deleted" };
            }
        }
    }
}
