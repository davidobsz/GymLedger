using GymLedger.Models;
using GymLedger.Models.Models;
using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Areas.Ledger
{
    public class GetSessionView
    {
        public GetSessionView()
        {
            Sessions = new List<SessionDetailView>();
        }

        public List<SessionDetailView> Sessions { get; set; }

        /// <summary>Sessions matching the search, before paging.</summary>
        public int Total { get; set; }
    }

    public class SessionDetailView
    {
        public int SessionId { get; set; }
        public string Exercise { get; set; }
        public DateTime? DateAdded { get; set; }
        public string DateAddedAsString { get; set; }
        public string DateAsString { get; set; }
        public string UniqueId { get; set; }
        public List<SetView> Sets { get; set; }
        public DateTime? Date { get; set; }
        public int NumOfSets { get; set; }
        public DateTime? DateModified { get; set; }
        public int? UserId { get; set; }

        // Edit form: whether the session used bodyweight, and the bodyweight it counts (its own, or My Stats for a new one)
        public bool UseBodyweight { get; set; }
        public bool AddExtraWeight { get; set; }
        public int? BodyweightKg { get; set; }
        public bool HasBodyweight { get; set; }

        /// <summary>Edit form: your exercises, so the session can only be moved to one that exists.</summary>
        public List<string> ExerciseNames { get; set; }
    }

    public class SetView
    {
        public int SessionId { get; set; }
        public string UniqueId { get; set; }
        [Range(0, 1000, ErrorMessage = "Reps must be between 0 and 1000")]
        public int Reps { get; set; }
        [Range(0, 2000, ErrorMessage = "Weight must be between 0 and 2000 kg")]
        public int Weight { get; set; }
        public int SetNumber { get; set; }

        /// <summary>Bodyweight sets: the bodyweight included in Weight. Null otherwise.</summary>
        public int? BodyweightKg { get; set; }
    }
}
