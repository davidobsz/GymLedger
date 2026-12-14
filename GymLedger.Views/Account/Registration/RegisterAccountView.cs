using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Account.Registration
{
    public class RegisterAccountView
    {
        // The detailed rules (characters, password strength) are checked in RegisterAccountCommand
        [Required(ErrorMessage = "Choose a username")]
        [StringLength(30, ErrorMessage = "Usernames must be 3 to 30 characters long")]
        public string Username { get; set; }

        [Required(ErrorMessage = "Choose a password")]
        [StringLength(128, ErrorMessage = "Password can't be longer than 128 characters")]
        public string Password { get; set; }
    }
}
