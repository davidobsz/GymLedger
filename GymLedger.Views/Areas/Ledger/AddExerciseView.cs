using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Areas.Ledger
{
    public class AddExerciseView
    {
        [StringLength(100, ErrorMessage = "Keep exercise names to 100 characters or fewer")]
        public string Name { get; set; }
    }
}
