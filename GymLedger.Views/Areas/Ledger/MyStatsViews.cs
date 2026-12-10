using GymLedger.Models.Models;
using System.Collections.Generic;

namespace GymLedger.Views.Areas.Ledger
{
    /// <summary>The My Stats page, plus the numbers worked out from it.</summary>
    public class MyStatsView
    {
        public double? HeightCm { get; set; }
        public double? WeightKg { get; set; }
        public string WeightDateIso { get; set; }
        public int? BirthYear { get; set; }
        public Sex Sex { get; set; }
        public int? TrainingDaysPerWeek { get; set; }
        public ActivityLevel ActivityLevel { get; set; }
        public int? RestingHeartRate { get; set; }
        public int? MaxHeartRate { get; set; }

        // Worked out
        public int? Age { get; set; }
        public double? Bmi { get; set; }
        public int? BmrKcal { get; set; }
        public int? MaintenanceKcal { get; set; }

        /// <summary>True when the activity level wasn't set and was guessed from the training days.</summary>
        public bool ActivityGuessed { get; set; }

        /// <summary>Days (not sessions) trained Monday to Sunday this week.</summary>
        public int TrainingDaysThisWeek { get; set; }

        /// <summary>Set once TrainingDaysThisWeek reaches the plan, e.g. "4 training days this week, one more than you planned."</summary>
        public string WeeklyCongrats { get; set; }

        /// <summary>Exercises whose latest session used bodyweight, so the session form can tick it for you.</summary>
        public List<string> BodyweightExercises { get; set; } = new List<string>();
    }

    public class SaveMyStatsView
    {
        public double? HeightCm { get; set; }
        public double? WeightKg { get; set; }
        public int? BirthYear { get; set; }
        public Sex Sex { get; set; }
        public int? TrainingDaysPerWeek { get; set; }
        public ActivityLevel ActivityLevel { get; set; }
        public int? RestingHeartRate { get; set; }
        public int? MaxHeartRate { get; set; }
    }

    /// <summary>Daily calories to reach a bodyweight goal by its date. An estimate (Mifflin-St Jeor x activity, 7700 kcal per kg).</summary>
    public class CalorieEstimateView
    {
        /// <summary>False when My Stats is missing something; MissingText says what.</summary>
        public bool Available { get; set; }
        public string MissingText { get; set; }

        public int MaintenanceKcal { get; set; }

        /// <summary>Only with a target date in the future.</summary>
        public int? TargetKcal { get; set; }

        /// <summary>TargetKcal - MaintenanceKcal: negative is a deficit.</summary>
        public int? DailyChangeKcal { get; set; }

        /// <summary>kg a week the goal needs (negative = losing).</summary>
        public double? KgPerWeek { get; set; }

        public string Summary { get; set; }
        public string Warning { get; set; }
        public bool ActivityGuessed { get; set; }
    }
}
