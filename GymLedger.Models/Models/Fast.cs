using System;

namespace GymLedger.Models.Models
{
    /// <summary>
    /// A fasting timer. Running while EndTime is null. All times are stored in UTC;
    /// the browser shows them in the user's own time zone.
    /// </summary>
    public class Fast : BaseModel
    {
        public int UserId { get; set; }
        public User User { get; set; }
        public string UniqueId { get; set; }

        /// <summary>Optional label, e.g. "16:8" or "Weekend fast".</summary>
        public string Name { get; set; }

        /// <summary>How long the fast is meant to last, in hours.</summary>
        public int TargetHours { get; set; }

        public DateTime StartTime { get; set; }

        /// <summary>When the fast was ended. Null while it is still running.</summary>
        public DateTime? EndTime { get; set; }
    }
}
