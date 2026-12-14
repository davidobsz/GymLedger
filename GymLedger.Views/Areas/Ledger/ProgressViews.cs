namespace GymLedger.Views.Areas.Ledger
{
    /// <summary>
    /// A new personal record found when a session is saved. Shown as a celebration toast.
    /// </summary>
    public class PersonalRecordView
    {
        public string ExerciseName { get; set; }

        /// <summary>The best set beat every other session's estimated one rep max (the same rule as the PR badge in the friends feed).</summary>
        public bool IsEstimatePr { get; set; }

        /// <summary>The heaviest weight ever logged for the exercise (any reps).</summary>
        public bool IsWeightPr { get; set; }

        public double Estimate { get; set; }
        public double PreviousEstimate { get; set; }

        /// <summary>One line for the toast, e.g. "New PR on Bench Press! 100 kg × 5 · est. 117 kg one rep max (+4 kg)".</summary>
        public string Text { get; set; }
    }

    /// <summary>
    /// What to try next time for an exercise, from the last session of it. Shown in the log-a-session form.
    /// </summary>
    public class ProgressHintView
    {
        public bool HasHint { get; set; }

        /// <summary>"increase" (every rep hit, add weight), "repeat" (reps missed, same weight), "beat" (one top set, beat it) or "reps" (bodyweight only, add a rep).</summary>
        public string Kind { get; set; }

        /// <summary>Short headline, e.g. "Try +2 kg".</summary>
        public string Title { get; set; }

        /// <summary>The explanation, e.g. "You hit every rep last time (3 × 5 at 100 kg). Try 102 kg for 3 × 5."</summary>
        public string Text { get; set; }

        /// <summary>Day of the last session, yyyy-MM-dd.</summary>
        public string LastDateIso { get; set; }

        // What "Use these numbers" fills in. Weight is the full load, or the extra kg when UseBodyweight is set.
        public int Sets { get; set; }
        public int Weight { get; set; }
        public int Reps { get; set; }
        public bool UseBodyweight { get; set; }
        public bool AddExtraWeight { get; set; }
    }
}
