using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Areas.Ledger
{
    public class CalculateOneRepMaxView
    {
        [Range(0, 2000, ErrorMessage = "Weight must be between 0 and 2000 kg")]
        public int Weight { get; set; }
        [Range(0, 1000, ErrorMessage = "Reps must be between 0 and 1000")]
        public int Reps { get; set; }
    }
}
