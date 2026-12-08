using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.BaseCommands;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    public class DeleteOneRepMaxCommandValidator : ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse> decorated;
        DeleteOneRepMaxCommand Command;

        public DeleteOneRepMaxCommandValidator(ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse> decorated, DeleteOneRepMaxCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();

            using (DataContext db = new DataContext())
            {
                var exists = db.OneRepMaxes.Any(e => e.UniqueId == this.Command.UniqueId && e.User.Username == this.Command.UserIdentity.Username);

                if (!exists)
                {
                    throw new Exception("Cannot find one rep max to delete");
                }
            }

            return this.decorated.Execute();
        }
    }

    public class DeleteOneRepMaxCommandHandler : ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse> decorated;
        DeleteOneRepMaxCommand Command;

        public DeleteOneRepMaxCommandHandler(ICommandHandler<DeleteOneRepMaxCommand, DataCommandResponse> decorated, DeleteOneRepMaxCommand command)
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

                var orm = db.OneRepMaxes.SingleOrDefault(r => r.UniqueId == this.Command.UniqueId && r.UserId == user.Id);

                if (orm == null)
                {
                    throw new Exception("Cannot find one rep max to delete");
                }

                db.OneRepMaxes.Remove(orm);
                db.SaveChanges();

                var response = new DataCommandResponse();

                response.Success = true;
                response.Message = "One rep max deleted successfully";

                return response;
            }
        }
    }
}
