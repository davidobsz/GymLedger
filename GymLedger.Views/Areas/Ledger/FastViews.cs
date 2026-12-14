using System.Collections.Generic;

namespace GymLedger.Views.Areas.Ledger
{
    public class GetFastsView
    {
        public List<FastView> Fasts { get; set; } = new List<FastView>();
    }

    /// <summary>
    /// One fasting timer. Times are ISO 8601 in UTC (e.g. "2026-12-09T08:00:00Z");
    /// the browser works out elapsed time, time left and the current phase from them.
    /// </summary>
    public class FastView
    {
        public string UniqueId { get; set; }
        public string Name { get; set; }
        public int TargetHours { get; set; }
        public string StartUtc { get; set; }
        public string EndUtc { get; set; }
        public bool IsActive { get; set; }
    }

    public class AddFastView
    {
        public string Name { get; set; }
        public int TargetHours { get; set; }

        /// <summary>ISO 8601 time the fast started. Empty means now.</summary>
        public string StartTimeUtc { get; set; }
    }

    public class EditFastView
    {
        public string UniqueId { get; set; }
        public string Name { get; set; }
        public int TargetHours { get; set; }
        public string StartTimeUtc { get; set; }

        /// <summary>Only used for fasts that have already ended.</summary>
        public string EndTimeUtc { get; set; }
    }
}
