using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Areas.Profile
{
    public class ChangePasswordView
    {
        public string UniqueId { get; set; }

        [Display(Name="Current Password")]
        [StringLength(128, ErrorMessage = "That password is too long")]
        public string CurrentPassword { get; set; }

        [Display(Name ="New Password")]
        [StringLength(128, ErrorMessage = "Password can't be longer than 128 characters")]
        public string NewPassword { get; set; }

        [Display(Name = "Confirm New Password")]
        [StringLength(128, ErrorMessage = "Password can't be longer than 128 characters")]
        public string ConfirmNewPassword { get; set; }
    }
}
