using GymLedger.Data;
using GymLedger.Domains.Account;
using GymLedger.Domains.Api.Commands;
using GymLedger.Domains.BaseCommands;
using GymLedger.Helpers.JwtAuth;
using GymLedger.Helpers.RateLimiting;
using GymLedger.Models.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GymLedger.Domains.Api.CommandHandlers
{
    public class LoginApiAccountCommandValidator : ICommandHandler<LoginApiAccountCommand, ApiDataCommandResponse>
    {
        private readonly ICommandHandler<LoginApiAccountCommand, ApiDataCommandResponse> decorated;
        private readonly LoginApiAccountCommand command;

        public LoginApiAccountCommandValidator(ICommandHandler<LoginApiAccountCommand, ApiDataCommandResponse> decorated, LoginApiAccountCommand command)
        {
            this.decorated = decorated ?? throw new ArgumentNullException(nameof(decorated));
            this.command = command ?? throw new ArgumentNullException(nameof(command));
        }

        public ApiDataCommandResponse Execute()
        {
            command.ValidateMe();

            using (var db = new DataContext())
            {
                // Lockout, per-IP limits and the password check (shared with the website)
                var user = LoginGuard.Verify(db, command.View.Username, command.View.Password);
                command.View.Username = user.Username;
            }

            return decorated.Execute();
        }
    }

    public class LoginApiAccountCommandHandler : ICommandHandler<LoginApiAccountCommand, ApiDataCommandResponse>
    {
        private readonly LoginApiAccountCommand command;

        public LoginApiAccountCommandHandler(LoginApiAccountCommand command)
        {
            this.command = command ?? throw new ArgumentNullException(nameof(command));
        }

        public ApiDataCommandResponse Execute()
        {
            using (var db = new DataContext())
            {
                var user = db.Users.SingleOrDefault(u => u.Username == command.View.Username);

                var login = new PreviousLogin
                {
                    UniqueId = Guid.NewGuid().ToString("N"),
                    LoginDate = DateTime.UtcNow,
                    DateAdded = DateTime.UtcNow,
                    DateModified = DateTime.UtcNow,
                    UserId = user.Id,
                    User = user
                };

                if (user.PreviousLogins == null)
                {
                    user.PreviousLogins = new List<PreviousLogin>();
                }

                user.PreviousLogins.Add(login);
                db.SaveChanges();

                return new ApiDataCommandResponse
                {
                    Success = true,
                    Token = JwtTokenHelper.GenerateToken(user),
                    RefreshToken = RefreshTokenHelper.Issue(db, user, ClientIp.Current()),
                    ExpiresIn = JwtTokenHelper.AccessTokenMinutes * 60,
                    Message = "Login successful."
                };
            }
        }
    }
}
