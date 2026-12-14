using GymLedger.Data;
using GymLedger.Domains.Account;
using GymLedger.Helpers.JwtAuth;
using GymLedger.Helpers.RateLimiting;
using System;
using System.Linq;

namespace GymLedger.Domains.Api.Auth
{
    public class ApiTokenPair
    {
        public string Token { get; set; }
        public string RefreshToken { get; set; }
        public int ExpiresIn { get; set; }
    }

    /// <summary>Refresh, log out and log out everywhere, for the Api's AuthController.</summary>
    public static class ApiAuthTokens
    {
        /// <summary>Swaps a refresh token for a new access token and a new refresh token.</summary>
        public static ApiTokenPair Refresh(string refreshToken)
        {
            var ip = ClientIp.Current();
            TimeSpan wait;
            // Plenty for real apps (one refresh every 15 minutes), stops anyone guessing tokens
            if (!RateLimiter.TryHit("refresh-ip:" + ip, 60, TimeSpan.FromMinutes(15), out wait))
            {
                throw new Exception("Too many requests. Please wait " + RateLimiter.Describe(wait) + " and try again.");
            }

            using (var db = new DataContext())
            {
                string newRefresh;
                var user = RefreshTokenHelper.Rotate(db, refreshToken, ip, out newRefresh);

                return new ApiTokenPair
                {
                    Token = JwtTokenHelper.GenerateToken(user),
                    RefreshToken = newRefresh,
                    ExpiresIn = JwtTokenHelper.AccessTokenMinutes * 60
                };
            }
        }

        /// <summary>Signs this device out by revoking its refresh token. Its access token runs out within 15 minutes.</summary>
        public static void Logout(string refreshToken)
        {
            using (var db = new DataContext())
            {
                RefreshTokenHelper.Revoke(db, refreshToken);
            }
        }

        /// <summary>Signs out every device and browser of the user the access token belongs to.</summary>
        public static void LogoutEverywhere(string accessToken)
        {
            var me = JwtTokenHelper.GetUserFromToken(accessToken); // throws UnauthorizedAccessException
            using (var db = new DataContext())
            {
                var user = db.Users.Single(u => u.Id == me.Id);
                AccountSecurity.SignOutEverywhere(db, user);
                db.SaveChanges();
            }
        }
    }
}
