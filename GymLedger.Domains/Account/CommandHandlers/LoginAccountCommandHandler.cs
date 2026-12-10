using GymLedger.Common.Enums;
using GymLedger.Data;
using GymLedger.Domains.Account.Commands;
using GymLedger.Domains.BaseCommands;
using GymLedger.Helpers.CookieAuth;
using GymLedger.Helpers.PasswordHelper;
using GymLedger.Models.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Domains.Account.CommandHandlers
{
    public class LoginAccountCommandValidator : ICommandHandler<LoginAccountCommand, DataCommandResponse>
    {
        readonly ICommandHandler<LoginAccountCommand, DataCommandResponse> decorated;
        LoginAccountCommand Command;

        public LoginAccountCommandValidator(ICommandHandler<LoginAccountCommand, DataCommandResponse> decorated, LoginAccountCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            using (DataContext db = new DataContext())
            {
                // Lockout, per-IP limits and the password check (shared with the API)
                var user = LoginGuard.Verify(db, this.Command.View.Username, this.Command.View.Password);

                // The handler looks the user up by this exact value
                this.Command.View.Username = user.Username;
            }

            return this.decorated.Execute();
        }
    }

    public class LoginAccountCommandHandler : ICommandHandler<LoginAccountCommand, DataCommandResponse>
    {
        readonly ICommandHandler<LoginAccountCommand, DataCommandResponse> decorated;
        LoginAccountCommand Command;

        public LoginAccountCommandHandler(ICommandHandler<LoginAccountCommand, DataCommandResponse> decorated, LoginAccountCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                // log user in
                var user = db.Users.SingleOrDefault(u => u.Username == this.Command.View.Username);
                AuthCookieHelper.CreateAuthCookie(user.Username, PasswordHelper.GetSecurityStamp(user.Password, user.SecurityVersion), true);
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

                var response = new DataCommandResponse();

                response.Success = true;
                response.Message = "Login Successful";

                return response;
            }
        }
    }

}
