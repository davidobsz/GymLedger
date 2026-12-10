using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Domains.BaseCommands
{
    public class ApiDataCommandResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string Token { get; set; }

        /// <summary>Set on login: swap it for a new access token at api/auth/refresh.</summary>
        public string RefreshToken { get; set; }

        /// <summary>Seconds until <see cref="Token"/> expires.</summary>
        public int ExpiresIn { get; set; }

        public Object Data { get; set; }
    }
}
