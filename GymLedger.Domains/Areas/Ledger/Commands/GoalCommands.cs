using GymLedger.Domains.BaseCommands;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Commands
{
    public class AddGoalCommand : ICommand<DataCommandResponse>
    {
        public AddGoalView View { get; set; }
        public User UserIdentity { get; set; }

        public AddGoalCommand(AddGoalView view, HttpContextBase context)
        {
            this.View = view;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (View == null) throw new Exception("Fill in the goal details");

            if (View.GoalType != GoalType.Lift && View.GoalType != GoalType.Bodyweight && !GoalCardio.IsCardio(View.GoalType))
            {
                throw new Exception("Choose what kind of goal this is");
            }

            if (GoalCardio.IsCardio(View.GoalType))
            {
                CardioGoal = GoalCommandRules.CheckCardio(View.GoalType, View.CardioType, View.TargetMeters, View.TargetWeight,
                    View.TargetTimeHours, View.TargetTimeMinutes, View.TargetTimeSeconds);
            }
            else if (View.GoalType == GoalType.Lift)
            {
                if (string.IsNullOrWhiteSpace(View.ExerciseName)) throw new Exception("Choose an exercise");
                GoalCommandRules.ValidateLift(View.TargetWeight, View.TargetSets, View.TargetReps);
            }
            else
            {
                GoalCommandRules.ValidateBodyweight(View.TargetWeight, "Target weight");
                if (!View.StartValue.HasValue) throw new Exception("Enter your current bodyweight");
                GoalCommandRules.ValidateBodyweight(View.StartValue.Value, "Current bodyweight");
                if (Math.Abs(View.StartValue.Value - View.TargetWeight) < 0.05)
                {
                    throw new Exception("Your target bodyweight is the same as your current one");
                }
            }

            // Habits repeat every week, so they have no end date
            if (GoalCardio.IsHabit(View.GoalType)) View.TargetDate = null;

            if (View.TargetDate.HasValue && View.TargetDate.Value.Date <= DateTime.Now.Date)
            {
                throw new Exception("Pick a target date in the future, or leave it empty");
            }
        }

        /// <summary>Cardio goals: the checked target, filled in by ValidateMe.</summary>
        public GoalCommandRules.CardioTarget CardioGoal { get; set; }
    }

    public class EditGoalCommand : ICommand<DataCommandResponse>
    {
        public EditGoalView View { get; set; }
        public User UserIdentity { get; set; }

        public EditGoalCommand(EditGoalView view, HttpContextBase context)
        {
            this.View = view;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (View == null || string.IsNullOrEmpty(View.UniqueId)) throw new Exception("Goal not found");

            if (View.CurrentValue.HasValue)
            {
                GoalCommandRules.ValidateBodyweight(View.CurrentValue.Value, "Current bodyweight");
            }
        }
    }

    public class DeleteGoalCommand : ICommand<DataCommandResponse>
    {
        public string UniqueId { get; set; }
        public User UserIdentity { get; set; }

        public DeleteGoalCommand(string uniqueId, HttpContextBase context)
        {
            this.UniqueId = uniqueId;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (string.IsNullOrEmpty(UniqueId)) throw new Exception("Goal not found");
        }
    }

    public static class GoalCommandRules
    {
        public class CardioTarget
        {
            public CardioType? Type;
            public int? Meters;
            public double Value;
        }

        /// <summary>Checks a cardio goal's target. TargetWeight carries the number; time goals use h / m / s.</summary>
        public static CardioTarget CheckCardio(GoalType goalType, string cardioType, int? meters, double value, int? hours, int? minutes, int? seconds)
        {
            var result = new CardioTarget();

            if (!string.IsNullOrWhiteSpace(cardioType) && goalType != GoalType.Steps)
            {
                CardioType parsed;
                if (!Enum.TryParse(cardioType.Trim(), true, out parsed) || !Enum.IsDefined(typeof(CardioType), parsed)) throw new Exception("Choose a kind of cardio");
                result.Type = parsed;
            }

            switch (goalType)
            {
                case GoalType.CardioSessions:
                    if (value < 1 || value > 21 || value != Math.Floor(value)) throw new Exception("Pick between 1 and 21 times a week");
                    break;
                case GoalType.CardioDistance:
                    if (result.Type == CardioType.Elliptical) throw new Exception("Elliptical sessions don't have a distance. Pick another kind of cardio, or a times-a-week goal.");
                    if (value < 0.1 || value > 2000) throw new Exception("Pick between 0.1 and 2000 km a week");
                    value = Math.Round(value, 2);
                    break;
                case GoalType.Steps:
                    if (value < 500 || value > 100000 || value != Math.Floor(value)) throw new Exception("Pick between 500 and 100,000 steps a day");
                    break;
                case GoalType.CardioTime:
                    if (!result.Type.HasValue) result.Type = CardioType.Run;
                    if (!GoalCardio.HasTimeGoals(result.Type.Value)) throw new Exception("Time goals are for runs, walks, hikes, rides, swims and rows");
                    if (GoalCardio.DistanceFor(result.Type.Value, meters) == null) throw new Exception("Choose a distance");
                    result.Meters = meters;
                    int h = hours ?? 0, m = minutes ?? 0, s = seconds ?? 0;
                    if (h < 0 || m < 0 || s < 0) throw new Exception("The time can't be negative");
                    long total = (long)h * 3600 + (long)m * 60 + s;
                    if (total < 10) throw new Exception("Enter a target time");
                    if (total > CardioCommandRules.MaxDurationSeconds) throw new Exception("The target time can be up to 48 hours");
                    var d = GoalCardio.DistanceFor(result.Type.Value, meters);
                    if (d.Meters / total > CardioStats.MaxSpeed(result.Type.Value)) throw new Exception("That time is faster than anyone can go. Check the time.");
                    value = total;
                    break;
            }

            result.Value = value;
            return result;
        }

        public static void ValidateLift(double weight, int sets, int reps)
        {
            if (weight <= 0 || weight > 1000) throw new Exception("Enter a target weight between 1 and 1000 kg");
            if (sets < 1 || sets > 20) throw new Exception("Sets must be between 1 and 20");
            if (reps < 1 || reps > 100) throw new Exception("Reps must be between 1 and 100");
        }

        public static void ValidateBodyweight(double weight, string label)
        {
            if (weight < 20 || weight > 400) throw new Exception(label + " must be between 20 and 400 kg");
        }
    }
}
