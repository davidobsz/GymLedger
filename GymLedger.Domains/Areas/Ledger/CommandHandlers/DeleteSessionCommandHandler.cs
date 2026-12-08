using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.BaseCommands;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    public class DeleteSessionCommandValidator : ICommandHandler<DeleteSessionCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteSessionCommand, DataCommandResponse> decorated;
        DeleteSessionCommand Command;

        public DeleteSessionCommandValidator(ICommandHandler<DeleteSessionCommand, DataCommandResponse> decorated, DeleteSessionCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();

            using (DataContext db = new DataContext())
            {
                var exists = db.Sessions.Any(s => s.UniqueId == this.Command.View.UniqueId && s.User.Username == this.Command.UserIdentity.Username);

                if (!exists)
                {
                    throw new Exception("This session does not exist");
                }
            };

            return this.decorated.Execute();
        }
    }

    public class DeleteSessionCommandHandler : ICommandHandler<DeleteSessionCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteSessionCommand, DataCommandResponse> decorated;
        DeleteSessionCommand Command;

        public DeleteSessionCommandHandler(ICommandHandler<DeleteSessionCommand, DataCommandResponse> decorated, DeleteSessionCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {

                // get user
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);

                var session = db.Sessions.SingleOrDefault(e => e.UniqueId == this.Command.View.UniqueId && e.UserId == user.Id);

                if (session == null)
                {
                    throw new Exception("This session does not exist");
                }

                db.Sessions.Remove(session);
                db.SaveChanges();

                var response = new DataCommandResponse();

                response.Success = true;
                response.Message = "Session Deleted successfully";

                return response;
            }
        }
    }
}
