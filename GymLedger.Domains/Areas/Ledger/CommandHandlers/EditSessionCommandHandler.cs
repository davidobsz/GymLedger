using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.BaseCommands;
using GymLedger.Models;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    public class EditSessionCommandValidator : ICommandHandler<EditSessionCommand, DataCommandResponse>
    {
        readonly ICommandHandler<EditSessionCommand, DataCommandResponse> decorated;
        EditSessionCommand Command;

        public EditSessionCommandValidator(ICommandHandler<EditSessionCommand, DataCommandResponse> decorated, EditSessionCommand command)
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

    public class EditSessionCommandHandler : ICommandHandler<EditSessionCommand, DataCommandResponse>
    {
        readonly ICommandHandler<EditSessionCommand, DataCommandResponse> decorated;
        EditSessionCommand Command;

        public EditSessionCommandHandler(ICommandHandler<EditSessionCommand, DataCommandResponse> decorated, EditSessionCommand command)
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

                var session = db.Sessions.Where(e => e.UniqueId == this.Command.View.UniqueId && e.UserId == user.Id).Include(s => s.Sets).FirstOrDefault();

                if (session == null)
                {
                    throw new Exception("This session does not exist");
                }

                session.Date = this.Command.View.Date;
                session.DateModified = DateTime.UtcNow;
                // An exercise name that isn't in your list used to be ignored silently (the old exercise stayed)
                var exercise = db.Exercises.FirstOrDefault(e => e.Name == this.Command.View.Exercise && e.UserId == user.Id);
                if (exercise == null) throw new Exception("Pick an exercise from your list");
                session.ExerciseId = exercise.Id;

                var postedSets = (this.Command.View.Sets ?? new List<SetView>()).Where(s => s != null).ToList();

                if (!postedSets.Any())
                {
                    throw new Exception("A session needs at least one set");
                }

                // Sets the user removed in the form: delete them (Remove on the DbSet, not the
                // collection, otherwise EF tries to null the required SessionId and fails)
                var postedNumbers = new HashSet<int>(postedSets.Select(s => s.SetNumber));
                foreach (var removed in session.Sets.Where(s => !postedNumbers.Contains(s.SetNumber)).ToList())
                {
                    db.Sets.Remove(removed);
                }

                // Bodyweight: keep the bodyweight the session was logged with, so a later weigh-in doesn't
                // rewrite history. A session switched to bodyweight now takes today's weight from My Stats.
                int? bodyweight = null;
                if (this.Command.View.UseBodyweight)
                {
                    bodyweight = session.Sets.Where(s => s.BodyweightKg.HasValue).Select(s => s.BodyweightKg).FirstOrDefault()
                                 ?? BodyStats.BodyweightForSets(db, user.Id);
                    if (!bodyweight.HasValue) throw new Exception(BodyStats.NoBodyweightMessage);
                }

                foreach (var set in postedSets)
                {
                    // Posted Weight is the extra weight for bodyweight sessions
                    int extra = this.Command.View.UseBodyweight && !this.Command.View.AddExtraWeight ? 0 : set.Weight;
                    int total = (bodyweight ?? 0) + extra;

                    // Check if the set exists in the current session
                    var existingSet = session.Sets.FirstOrDefault(s => s.SetNumber == set.SetNumber);
                    if (existingSet != null)
                    {
                        // Update the existing set
                        existingSet.Reps = set.Reps;
                        existingSet.SetNumber = set.SetNumber;
                        existingSet.Weight = total;
                        existingSet.BodyweightKg = bodyweight;
                    }
                    else
                    {
                        // Add new set if it doesn't exist
                        var newSet = new Set
                        {
                            Reps = set.Reps,
                            SetNumber = set.SetNumber,
                            Weight = total,
                            BodyweightKg = bodyweight,
                            UniqueId = Guid.NewGuid().ToString("N"), // new set: UniqueId is required and must be unique
                            SessionId = session.Id,
                            DateAdded = DateTime.UtcNow,
                            DateModified = DateTime.UtcNow
                        };
                        session.Sets.Add(newSet);
                    }
                }

                db.SaveChanges();

                var response = new DataCommandResponse();

                response.Success = true;
                response.Message = "Session edited successfully";

                return response;
            }
        }
    }
}
