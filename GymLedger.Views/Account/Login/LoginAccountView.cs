using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Views.Account.Login
{
    public class LoginAccountView
    {
        [Required(ErrorMessage = "Enter your username")]
        [StringLength(100, ErrorMessage = "That username is too long")]
        public string Username { get; set; }

        [Required(ErrorMessage = "Enter your password")]
        [StringLength(128, ErrorMessage = "That password is too long")]
        public string Password { get; set; }
    }

    /// <summary>Body for api/auth/refresh and api/auth/logout.</summary>
    public class RefreshTokenView
    {
        [Required(ErrorMessage = "refreshToken is required")]
        [StringLength(200)]
        public string RefreshToken { get; set; }
    }
}
