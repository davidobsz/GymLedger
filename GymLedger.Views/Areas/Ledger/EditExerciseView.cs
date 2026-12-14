using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Areas.Ledger
{
    public class EditExerciseView
    {
        public string UniqueId { get; set; }
        [StringLength(100, ErrorMessage = "Keep exercise names to 100 characters or fewer")]
        public string Name { get; set; }
    }
}
