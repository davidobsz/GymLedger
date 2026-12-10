using GymLedger.Models.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Models
{
    public class Set : BaseModel
    {
        public string UniqueId { get; set; }
        public int SetNumber { get; set; }

        /// <summary>
        /// The total load of the set in kg. For bodyweight sets (pull-ups, dips) this is bodyweight + extra
        /// weight, so volume, PRs, goals and friend comparisons count the bodyweight without special cases.
        /// </summary>
        public int Weight { get; set; }
        public int Reps { get; set; }

        /// <summary>
        /// Bodyweight sets only: the bodyweight (whole kg, from My Stats) included in Weight, saved when the
        /// set was logged so later weigh-ins don't rewrite history. Extra weight = Weight - BodyweightKg.
        /// Null for ordinary sets.
        /// </summary>
        public int? BodyweightKg { get; set; }

        // Foreign Key
        public int SessionId { get; set; }

        // Navigator Property
        public Session Session { get; set; }
    }
}
