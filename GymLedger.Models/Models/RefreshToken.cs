using System;

namespace GymLedger.Models.Models
{
    /// <summary>
    /// A long-lived token an app swaps for a new short-lived access token (JWT).
    /// Only a SHA-256 hash of the token is stored, so a database leak can't be used to sign in.
    /// Each refresh replaces the token with a new one (rotation); presenting an already used
    /// token revokes every token the user has, because it means one was copied.
    /// </summary>
    public class RefreshToken : BaseModel
    {
        public int UserId { get; set; }
        public User User { get; set; }

        /// <summary>Base64 SHA-256 of the token the app holds.</summary>
        public string TokenHash { get; set; }

        public DateTime ExpiresUtc { get; set; }
        public DateTime? RevokedUtc { get; set; }

        /// <summary>Hash of the token that replaced this one, when it was used to refresh.</summary>
        public string ReplacedByHash { get; set; }

        /// <summary>The user's security stamp when issued. A password change or "sign out everywhere" makes it stale.</summary>
        public string Stamp { get; set; }

        public string CreatedByIp { get; set; }
    }
}
