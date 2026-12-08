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
                bool exists = db.Users.Any(u => u.Username == this.Command.View.Username);

                if (!exists)
                {
                    throw new Exception("Username or password incorrect");
                }

                if(exists)
                {
                    var user = db.Users.Where(u => u.Username == this.Command.View.Username).FirstOrDefault();

                    if (user.IsLockedOut)
                    {
                        if (user.LockedOutDate.Value.AddMinutes(15) > DateTime.UtcNow)
                        {
                            throw new Exception("You have been locked out of your account for multiple failed login attempts");
                        }

                        if (user.LockedOutDate.Value.AddMinutes(15) < DateTime.UtcNow)
                        {
                            user.LockedOutDate = null;
                            user.IsLockedOut = false;
                            user.FailedLoginAttempts = 0;

                            db.SaveChanges();
                        }
                        
                    }

                    if (!PasswordHelper.VerifyPassword(this.Command.View.Password, user.Password))
                    {
                        user.FailedLoginAttempts += 1;
                        db.SaveChanges();

                        if (user.FailedLoginAttempts > 4)
                        {
                            user.LockedOutDate = DateTime.UtcNow;
                            user.IsLockedOut = true;

                            db.SaveChanges();

                            throw new Exception("You have been locked out of your account for multiple failed login attempts");
                        }

                        throw new Exception("Username or password is incorrect");
                    }

                    // Successful login: reset the failed counter and upgrade old unsalted hashes
                    user.FailedLoginAttempts = 0;
                    if (PasswordHelper.NeedsRehash(user.Password))
                    {
                        user.Password = PasswordHelper.HashPassword(this.Command.View.Password);
                    }
                    db.SaveChanges();
                }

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
                AuthCookieHelper.CreateAuthCookie(user.Username, PasswordHelper.GetSecurityStamp(user.Password), true);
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
