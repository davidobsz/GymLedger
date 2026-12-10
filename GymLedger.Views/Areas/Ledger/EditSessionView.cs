using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Areas.Ledger
{
    public class EditSessionView
    {
        public string UniqueId { get; set; }
        [StringLength(100)]
        public string Exercise { get; set; }
        public List<SetView> Sets { get; set; }
        public DateTime? Date { get; set; }

        /// <summary>Same meaning as on AddSessionView: Sets[].Weight is then the extra weight.</summary>
        public bool UseBodyweight { get; set; }
        public bool AddExtraWeight { get; set; }
    }
}
