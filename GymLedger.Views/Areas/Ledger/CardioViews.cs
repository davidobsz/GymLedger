using System.Collections.Generic;

namespace GymLedger.Views.Areas.Ledger
{
    /// <summary>Everything the Cardio page needs: your activities, best efforts and the VO2 max estimate.</summary>
    public class CardioOverviewView
    {
        /// <summary>Newest first. Routes are left out (they're loaded with an activity's details).</summary>
        public List<CardioActivityView> Activities { get; set; } = new List<CardioActivityView>();

        /// <summary>Best times over standard distances, one group per cardio type that has them.</summary>
        public List<CardioBestEffortGroupView> BestEfforts { get; set; } = new List<CardioBestEffortGroupView>();

        public CardioVo2MaxView Vo2Max { get; set; } = new CardioVo2MaxView();

        /// <summary>The running VO2 max estimate after each run, oldest first, for the trend chart.</summary>
        public List<CardioVo2PointView> Vo2History { get; set; } = new List<CardioVo2PointView>();
    }

    public class CardioActivityView
    {
        public string UniqueId { get; set; }

        /// <summary>"Run", "Walk", "Cycle", "Swim", "Row", "Hike", "Elliptical" or "Other".</summary>
        public string Type { get; set; }
        public string Name { get; set; }

        /// <summary>ISO 8601 in UTC, e.g. "2026-12-10T07:30:00Z".</summary>
        public string StartUtc { get; set; }
        public int DurationSeconds { get; set; }
        public double? DistanceKm { get; set; }
        public int? AvgHeartRate { get; set; }
        public int? MaxHeartRate { get; set; }
        public int? ElevationGainM { get; set; }
        public string Notes { get; set; }

        /// <summary>Walks, hikes and runs: typed-in steps, or an estimate from distance and height.</summary>
        public int? Steps { get; set; }
        public bool StepsIsEstimate { get; set; }

        public bool IsGpsTracked { get; set; }
        public bool HasRoute { get; set; }

        /// <summary>Seconds per km, when there's a distance.</summary>
        public double? PaceSecondsPerKm { get; set; }

        /// <summary>Daniels VDOT of this run (runs of 1.5 km and 3.5 minutes or more only).</summary>
        public double? Vdot { get; set; }

        /// <summary>Standard distances this activity set a new best on when it was done, e.g. "5K".</summary>
        public List<string> NewBests { get; set; } = new List<string>();
    }

    /// <summary>One activity with its GPS route, for the details modal.</summary>
    public class CardioDetailView : CardioActivityView
    {
        /// <summary>Segments of [lat, lng, seconds] points, or null.</summary>
        public string RouteJson { get; set; }

        // The duration split up for the form's hours / minutes / seconds boxes
        public int DurationHours { get { return DurationSeconds / 3600; } }
        public int DurationMinutesPart { get { return (DurationSeconds % 3600) / 60; } }
        public int DurationSecondsPart { get { return DurationSeconds % 60; } }
    }

    public class CardioBestEffortGroupView
    {
        public string Type { get; set; }
        public List<CardioBestEffortView> Efforts { get; set; } = new List<CardioBestEffortView>();
    }

    public class CardioBestEffortView
    {
        /// <summary>Distance in metres, used as the key, e.g. 5000.</summary>
        public int Meters { get; set; }

        /// <summary>"1K", "1 mile", "5K", "10K", "Half marathon", "Marathon", ...</summary>
        public string Label { get; set; }

        /// <summary>Best time in seconds, or null when nothing has covered this distance yet.</summary>
        public double? BestSeconds { get; set; }
        public string BestStartUtc { get; set; }
        public string BestActivityId { get; set; }

        /// <summary>True when the best comes from scaling a manual entry's time, not from a GPS split.</summary>
        public bool BestIsEstimate { get; set; }

        /// <summary>Runs only: the time your VO2 max estimate predicts for this distance.</summary>
        public double? PredictedSeconds { get; set; }

        /// <summary>Every effort over this distance, oldest first, for the progress chart.</summary>
        public List<CardioEffortPointView> History { get; set; } = new List<CardioEffortPointView>();
    }

    public class CardioEffortPointView
    {
        public string StartUtc { get; set; }
        public double Seconds { get; set; }
        public string ActivityId { get; set; }
        public bool IsEstimate { get; set; }
    }

    /// <summary>VO2 max estimates. Always an estimate: a lab test is the only way to measure it.</summary>
    public class CardioVo2MaxView
    {
        /// <summary>The headline number: the run based one when there is one, else the heart rate one.</summary>
        public double? Estimate { get; set; }

        /// <summary>"vdot" or "heartRate", saying which method Estimate came from.</summary>
        public string Method { get; set; }

        // Daniels VDOT from your best recent run
        public double? Vdot { get; set; }
        public string VdotActivityId { get; set; }
        public string VdotStartUtc { get; set; }
        public string VdotFrom { get; set; }

        /// <summary>True when there's no run in the last 12 weeks, so the VDOT is from an older run.</summary>
        public bool VdotIsOld { get; set; }

        // Heart rate ratio (Uth et al.): 15.3 x max HR / resting HR
        public double? HeartRateEstimate { get; set; }
        public int? RestingHeartRate { get; set; }
        public int? MaxHeartRate { get; set; }

        /// <summary>Where the max heart rate came from: "My Stats", "your cardio log" or "your age".</summary>
        public string MaxHeartRateSource { get; set; }

        public int? Age { get; set; }

        /// <summary>What's missing for the heart rate estimate, e.g. "Add your resting heart rate in My Stats".</summary>
        public string HeartRateMissing { get; set; }
    }

    public class CardioVo2PointView
    {
        public string StartUtc { get; set; }
        public double Value { get; set; }
    }

    /// <summary>The add form, used both for manual entries and for saving a GPS track.</summary>
    public class AddCardioView
    {
        public string Type { get; set; }
        public string Name { get; set; }

        /// <summary>ISO 8601 start time. Empty means now minus the duration.</summary>
        public string StartTimeUtc { get; set; }

        public int? DurationHours { get; set; }
        public int? DurationMinutes { get; set; }
        public int? DurationSeconds { get; set; }

        public double? DistanceKm { get; set; }
        public int? AvgHeartRate { get; set; }
        public int? MaxHeartRate { get; set; }
        public int? ElevationGainM { get; set; }
        public string Notes { get; set; }

        /// <summary>Walks, hikes and runs. Empty = estimate from distance and height.</summary>
        public int? Steps { get; set; }

        /// <summary>Only from the GPS tracker.</summary>
        public string RouteJson { get; set; }
        public bool IsGpsTracked { get; set; }
    }

    public class EditCardioView : AddCardioView
    {
        public string UniqueId { get; set; }
    }
}
