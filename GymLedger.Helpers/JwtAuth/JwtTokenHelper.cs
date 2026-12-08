using System;
using System.Configuration;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using GymLedger.Models.Models;
using Microsoft.IdentityModel.Tokens;

namespace GymLedger.Helpers.JwtAuth
{
    public static class JwtTokenHelper
    {
        private const string SecretKeySetting = "JwtSecretKey";
        private const int MinimumKeyLength = 32;

        private static readonly Lazy<byte[]> SigningKey = new Lazy<byte[]>(LoadSigningKey);

        /// <summary>
        /// Reads the signing key from appSettings["JwtSecretKey"]. In the Api project that value lives in
        /// Secrets.config, which is git-ignored (see Secrets.config.example).
        /// </summary>
        private static byte[] LoadSigningKey()
        {
            var secret = ConfigurationManager.AppSettings[SecretKeySetting];

            if (string.IsNullOrWhiteSpace(secret) || secret.Length < MinimumKeyLength || secret.StartsWith("REPLACE_", StringComparison.Ordinal))
            {
                throw new ConfigurationErrorsException(
                    $"appSettings '{SecretKeySetting}' is missing or shorter than {MinimumKeyLength} characters. " +
                    "Copy Secrets.config.example to Secrets.config in the Api project and set a long random value.");
            }

            return Encoding.UTF8.GetBytes(secret);
        }

        public static string GenerateToken(User user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = SigningKey.Value;

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
                }),
                Expires = DateTime.UtcNow.AddHours(2),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public static User GetUserFromToken(string token)
        {
            var handler = new JwtSecurityTokenHandler();
            var key = SigningKey.Value;
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                RequireSignedTokens = true,
                IssuerSigningKey = new SymmetricSecurityKey(key)
            };

            try
            {
                var principal = handler.ValidateToken(token, validationParameters, out var validatedToken);
                var username = principal.Identity.Name;

                // Now fetch the user by username
                using (var db = new Data.DataContext())
                {
                    var user = db.Users.SingleOrDefault(u => u.Username == username);
                    if (user == null) throw new Exception("User not found.");
                    return user;
                }
            }
            catch (Exception)
            {
                throw new UnauthorizedAccessException("Invalid token.");
            }
        }
    }
}
