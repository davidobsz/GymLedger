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

            if (View.GoalType != GoalType.Lift && View.GoalType != GoalType.Bodyweight)
            {
                throw new Exception("Choose what kind of goal this is");
            }

            if (View.GoalType == GoalType.Lift)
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

            if (View.TargetDate.HasValue && View.TargetDate.Value.Date <= DateTime.Now.Date)
            {
                throw new Exception("Pick a target date in the future, or leave it empty");
            }
        }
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

    internal static class GoalCommandRules
    {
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
