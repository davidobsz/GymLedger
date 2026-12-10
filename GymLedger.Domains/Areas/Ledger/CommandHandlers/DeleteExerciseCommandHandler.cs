using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.BaseCommands;
using GymLedger.Models.Models;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    public class DeleteExerciseCommandValidator : ICommandHandler<DeleteExerciseCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteExerciseCommand, DataCommandResponse> decorated;
        DeleteExerciseCommand Command;

        public DeleteExerciseCommandValidator(ICommandHandler<DeleteExerciseCommand, DataCommandResponse> decorated, DeleteExerciseCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();

            return this.decorated.Execute();
        }
    }

    public class DeleteExerciseCommandHandler : ICommandHandler<DeleteExerciseCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteExerciseCommand, DataCommandResponse> decorated;
        DeleteExerciseCommand Command;

        public DeleteExerciseCommandHandler(ICommandHandler<DeleteExerciseCommand, DataCommandResponse> decorated, DeleteExerciseCommand command)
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

                var exercise = db.Exercises.SingleOrDefault(e => e.UniqueId == this.Command.View.UniqueId && e.UserId == user.Id);

                if (exercise == null)
                {
                    throw new Exception("This exercise does not exist");
                }

                // Goals for this exercise can't be tracked any more
                db.Goals.RemoveRange(db.Goals.Where(g => g.ExerciseId == exercise.Id && g.UserId == exercise.UserId));
                // Its sessions and one rep maxes too. There is no foreign key from them to Exercises, so they
                // used to stay behind as orphans: still counted in volume, charts and friends' stats, shown
                // with no exercise name, and a dateless max broke the one rep max list. Sets and kudos
                // go with their session (cascade).
                db.Sessions.RemoveRange(db.Sessions.Where(s => s.ExerciseId == exercise.Id && s.UserId == exercise.UserId));
                db.OneRepMaxes.RemoveRange(db.OneRepMaxes.Where(m => m.ExerciseId == exercise.Id && m.UserId == exercise.UserId));
                db.Exercises.Remove(exercise);
                db.SaveChanges();

                var response = new DataCommandResponse();

                response.Success = true;
                response.Message = "Exercise Deleted successfully";

                return response;
            }
        }
    }
}
