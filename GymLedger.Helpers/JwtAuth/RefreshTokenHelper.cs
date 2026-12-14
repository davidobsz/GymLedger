using GymLedger.Data;
using GymLedger.Models.Models;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace GymLedger.Helpers.JwtAuth
{
    /// <summary>
    /// Issues, rotates and revokes refresh tokens. See <see cref="RefreshToken"/>.
    /// </summary>
    public static class RefreshTokenHelper
    {
        public const int LifetimeDays = 30;

        /// <summary>Most refresh tokens one user can hold (one per signed-in device). The oldest are revoked past this.</summary>
        private const int MaxActivePerUser = 10;

        /// <summary>Creates a refresh token for the user and returns the raw value (only the hash is stored).</summary>
        public static string Issue(DataContext db, User user, string ip)
        {
            var raw = NewRawToken();
            var now = DateTime.UtcNow;

            db.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                TokenHash = Hash(raw),
                ExpiresUtc = now.AddDays(LifetimeDays),
                Stamp = Stamp(user),
                CreatedByIp = Truncate(ip, 64),
                DateAdded = now,
                DateModified = now,
            });

            // Keep the list tidy: drop expired/revoked rows older than a week, cap active ones
            var cutoff = now.AddDays(-7);
            var stale = db.RefreshTokens.Where(t => t.UserId == user.Id && (t.ExpiresUtc < now || (t.RevokedUtc != null && t.RevokedUtc < cutoff))).ToList();
            db.RefreshTokens.RemoveRange(stale);

            var active = db.RefreshTokens
                .Where(t => t.UserId == user.Id && t.RevokedUtc == null && t.ExpiresUtc > now)
                .OrderByDescending(t => t.DateAdded)
                .ToList();
            foreach (var old in active.Skip(MaxActivePerUser - 1))
            {
                old.RevokedUtc = now;
                old.DateModified = now;
            }

            db.SaveChanges();
            return raw;
        }

        /// <summary>
        /// Swaps a refresh token for a new one. Returns the user and the new raw token.
        /// Throws UnauthorizedAccessException when the token is unknown, expired, revoked or stale.
        /// Reusing a token that was already swapped revokes all of the user's tokens.
        /// </summary>
        public static User Rotate(DataContext db, string raw, string ip, out string newRaw)
        {
            newRaw = null;
            if (string.IsNullOrWhiteSpace(raw) || raw.Length > 200) throw new UnauthorizedAccessException("Please log in again.");

            var hash = Hash(raw.Trim());
            var token = db.RefreshTokens.Include("User").SingleOrDefault(t => t.TokenHash == hash);
            if (token == null || token.User == null) throw new UnauthorizedAccessException("Please log in again.");

            var now = DateTime.UtcNow;

            if (token.RevokedUtc != null)
            {
                if (token.ReplacedByHash != null)
                {
                    // An old token came back after it was swapped: someone has a copy. Cut off everything.
                    RevokeAll(db, token.UserId);
                    db.SaveChanges();
                }
                throw new UnauthorizedAccessException("Please log in again.");
            }

            if (token.ExpiresUtc <= now || !PasswordHelper.PasswordHelper.FixedTimeEquals(token.Stamp, Stamp(token.User)))
            {
                token.RevokedUtc = now;
                token.DateModified = now;
                db.SaveChanges();
                throw new UnauthorizedAccessException("Please log in again.");
            }

            newRaw = NewRawToken();
            var newHash = Hash(newRaw);

            token.RevokedUtc = now;
            token.ReplacedByHash = newHash;
            token.DateModified = now;

            db.RefreshTokens.Add(new RefreshToken
            {
                UserId = token.UserId,
                TokenHash = newHash,
                // Rotation doesn't extend the sign-in forever: the new token ends when the old one would have
                ExpiresUtc = token.ExpiresUtc,
                Stamp = token.Stamp,
                CreatedByIp = Truncate(ip, 64),
                DateAdded = now,
                DateModified = now,
            });

            db.SaveChanges();
            return token.User;
        }

        /// <summary>Revokes one token (log out on this device). Unknown tokens are ignored.</summary>
        public static void Revoke(DataContext db, string raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Length > 200) return;
            var hash = Hash(raw.Trim());
            var token = db.RefreshTokens.SingleOrDefault(t => t.TokenHash == hash);
            if (token == null || token.RevokedUtc != null) return;

            token.RevokedUtc = DateTime.UtcNow;
            token.DateModified = token.RevokedUtc;
            db.SaveChanges();
        }

        /// <summary>Marks every active token of the user revoked. The caller saves.</summary>
        public static void RevokeAll(DataContext db, int userId)
        {
            var now = DateTime.UtcNow;
            foreach (var t in db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedUtc == null).ToList())
            {
                t.RevokedUtc = now;
                t.DateModified = now;
            }
        }

        private static string Stamp(User user)
        {
            return PasswordHelper.PasswordHelper.GetSecurityStamp(user.Password, user.SecurityVersion);
        }

        private static string NewRawToken()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            // URL-safe base64 without padding
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private static string Hash(string raw)
        {
            using (var sha = SHA256.Create())
            {
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(raw)));
            }
        }

        private static string Truncate(string value, int max)
        {
            if (value == null) return null;
            return value.Length > max ? value.Substring(0, max) : value;
        }
    }
}
