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
    public class AddSessionView
    {
        [StringLength(100)]
        public string ExerciseName { get; set; }  // Selected Exercise
        public DateTime? Date { get; set; }
        public List<Exercise> Exercises { get; set; }  // List of Exercises for dropdown
        public List<SetViewModel> Sets { get; set; }

        /// <summary>Bodyweight exercise (pull-ups, dips): each set's load is your bodyweight from My Stats plus its Weight.</summary>
        public bool UseBodyweight { get; set; }

        /// <summary>With UseBodyweight: the Weight column is extra weight (belt, vest). Without it, extra weight is 0.</summary>
        public bool AddExtraWeight { get; set; }

        // For the form only
        public double? CurrentBodyweight { get; set; }
        public List<string> BodyweightExercises { get; set; }
    }

    public class SetViewModel
    {
        [Range(0, 1000)]
        public int SetNumber { get; set; }
        [Range(0, 2000, ErrorMessage = "Weight must be between 0 and 2000 kg")]
        public int Weight { get; set; }
        [Range(0, 1000, ErrorMessage = "Reps must be between 0 and 1000")]
        public int Reps { get; set; }
    }

}
