using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Areas.Ledger
{
    public class EditOneRepMaxView
    {
        public string UniqueId { get; set; }

        [Range(0.0, 2000.0, ErrorMessage = "Weight must be between 0 and 2000 kg")]
        public float Weight { get; set; }

        public DateTime? Date { get; set; }

        public bool IncludeInGoals { get; set; }
    }
}
