using GymLedger.Models.Models;
using System;
using System.Collections.Generic;

namespace GymLedger.Views.Areas.Ledger
{
    public class GetGoalsView
    {
        public GetGoalsView()
        {
            Goals = new List<GoalView>();
        }

        public List<GoalView> Goals { get; set; }
    }

    /// <summary>A goal with its progress worked out, for the goals page, the dashboard and the edit modal.</summary>
    public class GoalView
    {
        public string UniqueId { get; set; }
        public GoalType GoalType { get; set; }
        public bool IsBodyweight { get { return GoalType == GoalType.Bodyweight; } }
        public bool IsCardio { get { return GoalType >= GoalType.CardioSessions; } }

        /// <summary>Weekly cardio, weekly distance and daily steps goals: ongoing habits, never "achieved" for good.</summary>
        public bool IsHabit { get { return GoalType == GoalType.CardioSessions || GoalType == GoalType.CardioDistance || GoalType == GoalType.Steps; } }

        /// <summary>Font Awesome icon, e.g. "fa-person-running".</summary>
        public string Icon { get; set; }

        // Cardio goals
        /// <summary>"Run", "Cycle", ... or null for any cardio.</summary>
        public string CardioType { get; set; }
        public int? TargetMeters { get; set; }

        /// <summary>The target in words, e.g. "3 a week", "20 km a week", "10,000 a day", "25:00".</summary>
        public string TargetText { get; set; }

        /// <summary>Cardio goals: what it takes to hit the target date, e.g. "Needs ~10 s faster a week".</summary>
        public string NeededText { get; set; }

        public string Title { get; set; }
        public string Detail { get; set; }

        public string ExerciseName { get; set; }
        public string ExerciseUniqueId { get; set; }

        public int TargetSets { get; set; }
        public int TargetReps { get; set; }
        public double TargetWeight { get; set; }
        public double? StartValue { get; set; }
        public double? CurrentValue { get; set; }

        /// <summary>Lift goals: the set behind CurrentValue / StartValue, e.g. "100 kg × 6".
        /// The values themselves are that set's strength in kg at the target reps (Epley).</summary>
        public string CurrentText { get; set; }
        public string StartText { get; set; }

        /// <summary>0 to 100.</summary>
        public int Progress { get; set; }

        public bool IsAchieved { get; set; }

        /// <summary>achieved | on-pace | behind | overdue | early | no-progress | no-deadline | no-data</summary>
        public string Status { get; set; }
        public string StatusText { get; set; }

        /// <summary>kg per week still needed to hit the target date, when there is one.</summary>
        public double? NeededPerWeek { get; set; }

        public int? DaysLeft { get; set; }

        // Dates as yyyy-MM-dd so the browser can format them without time zone surprises
        public string TargetDateIso { get; set; }
        public string AchievedDateIso { get; set; }
        public string StartDateIso { get; set; }
        public string CurrentValueDateIso { get; set; }

        /// <summary>Your own active bodyweight goals only (never sent to friends): daily calories to hit the target.</summary>
        public CalorieEstimateView Calories { get; set; }
    }

    public class AddGoalView
    {
        public GoalType GoalType { get; set; }
        public string ExerciseName { get; set; }
        public int TargetSets { get; set; }
        public int TargetReps { get; set; }
        public double TargetWeight { get; set; }

        /// <summary>Bodyweight goals: today's weight.</summary>
        public double? StartValue { get; set; }

        public DateTime? TargetDate { get; set; }

        // Cardio goals (the target number itself is TargetWeight; time goals use the h / m / s below)
        /// <summary>"Run", "Cycle", ... Empty means any cardio (habit goals only).</summary>
        public string CardioType { get; set; }
        public int? TargetMeters { get; set; }
        public int? TargetTimeHours { get; set; }
        public int? TargetTimeMinutes { get; set; }
        public int? TargetTimeSeconds { get; set; }

        public List<Exercise> Exercises { get; set; }

        /// <summary>From My Stats, to fill in "Current bodyweight".</summary>
        public double? CurrentBodyweight { get; set; }
    }

    public class EditGoalView
    {
        public string UniqueId { get; set; }
        public int TargetSets { get; set; }
        public int TargetReps { get; set; }
        public double TargetWeight { get; set; }
        public DateTime? TargetDate { get; set; }

        /// <summary>Bodyweight goals: a new weigh-in. Left empty to keep the current one.</summary>
        public double? CurrentValue { get; set; }

        /// <summary>Cardio time goals: the target time.</summary>
        public int? TargetTimeHours { get; set; }
        public int? TargetTimeMinutes { get; set; }
        public int? TargetTimeSeconds { get; set; }
    }
}
