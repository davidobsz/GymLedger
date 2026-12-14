using GymLedger.Models.Models;
using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Areas.Ledger
{
    public class AddOneRepMaxView
    {
        public string ExerciseName { get; set; }  // Selected Exercise
        public DateTime? Date { get; set; }
        public List<Exercise> Exercises { get; set; }  // List of Exercises for dropdown
        [Range(0.0, 2000.0, ErrorMessage = "Weight must be between 0 and 2000 kg")]
        public float Weight { get; set; }
        public bool IncludeInGoals { get; set; }
    }
}
