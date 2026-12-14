using GymLedger.Models.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Areas.Profile
{
    public class MyProfileApiView
    {
        public DateTime? DateAdded { get; set; }
        public string Username { get; set; }
        public string UniqueId { get; set; }
    }
}
