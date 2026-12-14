using System;

namespace GymLedger.Models.Models
{
    public enum GoalType
    {
        /// <summary>Lift a weight for a number of sets and reps, e.g. bench 100 kg, or squat 5x5 at 120 kg.</summary>
        Lift = 1,

        /// <summary>Reach a bodyweight. The current weight is entered by hand on the goal.</summary>
        Bodyweight = 2,

        // Cardio goals. TargetWeight holds the target number for these (see each one), and
        // Goal.CardioType narrows them to one kind of cardio (null = any).

        /// <summary>A habit: TargetWeight cardio activities every week (Monday to Sunday).</summary>
        CardioSessions = 3,

        /// <summary>A habit: TargetWeight km of cardio every week (Monday to Sunday).</summary>
        CardioDistance = 4,

        /// <summary>A habit: an average of TargetWeight steps a day over the last 7 days, from walks, hikes and runs.</summary>
        Steps = 5,

        /// <summary>A one-off: cover TargetMeters in TargetWeight seconds or less, e.g. a 5K in 25:00.</summary>
        CardioTime = 6
    }

    public class Goal : BaseModel
    {
        public int UserId { get; set; }
        public User User { get; set; }
        public string UniqueId { get; set; }

        public GoalType GoalType { get; set; }

        // Lift goals: the exercise, and the sets x reps that have to be done at TargetWeight in one session
        public int? ExerciseId { get; set; }
        public int TargetSets { get; set; }
        public int TargetReps { get; set; }

        /// <summary>Weight to lift, or the bodyweight to reach (kg). Cardio goals: the target number (see GoalType).</summary>
        public double TargetWeight { get; set; }

        /// <summary>Cardio goals: only count this kind of cardio. Null counts any.</summary>
        public CardioType? CardioType { get; set; }

        /// <summary>CardioTime goals: the distance in metres, a key from the best-times list (5000 for 5K).</summary>
        public int? TargetMeters { get; set; }

        /// <summary>Where you were when the goal was set (best qualifying lift, or bodyweight). Used for the progress bar and pace.</summary>
        public double? StartValue { get; set; }

        // Bodyweight goals: the latest weigh-in
        public double? CurrentValue { get; set; }
        public DateTime? CurrentValueDate { get; set; }

        public DateTime? TargetDate { get; set; }

        /// <summary>Set for bodyweight goals when a weigh-in reaches the target. Lift goals work this out from the logged sessions.</summary>
        public DateTime? AchievedDate { get; set; }
    }
}
