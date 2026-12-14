using GymLedger.Data;
using GymLedger.Domains.Areas.Profile.Commands;
using GymLedger.Domains.BaseCommands;
using GymLedger.Helpers.PasswordHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Domains.Areas.Profile.CommandHandlers
{
    public class DeleteUserCommandValidator: ICommandHandler<DeleteUserCommand, DataCommandResponse> 
    {
        readonly ICommandHandler<DeleteUserCommand, DataCommandResponse> decorated;
        DeleteUserCommand Command;
        public DeleteUserCommandValidator(ICommandHandler<DeleteUserCommand, DataCommandResponse> decorated, DeleteUserCommand command) 
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();

            using (DataContext db = new DataContext())
            {
                bool exists = db.Users.Any(u => u.Username == this.Command.UserIdentity.Username);

                if (!exists)
                {
                    throw new Exception("Could not find user");
                }

                if (exists)
                {
                    var user = db.Users.Where(u => u.Username == this.Command.UserIdentity.Username).FirstOrDefault();
                    var previousPasswords = db.PreviousPasswords.Where(u => u.UserId == user.Id).OrderByDescending(u => u.DateAdded).Take(5).ToList();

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

                    if (!PasswordHelper.VerifyPassword(this.Command.View.CurrentPassword, user.Password))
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
                }
            }

            return this.decorated.Execute();
        }
    }

    public class DeleteUserCommandHandler : ICommandHandler<DeleteUserCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteUserCommand, DataCommandResponse> decorated;
        DeleteUserCommand Command;
        public DeleteUserCommandHandler(ICommandHandler<DeleteUserCommand, DataCommandResponse> decorated, DeleteUserCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {

                var user = db.Users.Where(u => u.Username == this.Command.UserIdentity.Username).SingleOrDefault();

                // Friendships, blocks and kudos given aren't cascaded by the database; remove them here
                GymLedger.Domains.Account.AccountSecurity.RemoveSocialRows(db, user.Id);
                db.Users.Remove(user);
                db.SaveChanges();
                Helpers.CookieAuth.AuthCookieHelper.ForgetUser(user.Username);

                var response = new DataCommandResponse();

                response.Success = true;
                response.Message = "User deleted successfully";
                Helpers.CookieAuth.AuthCookieHelper.Logout();

                return response;
            }
        }
    }
}
