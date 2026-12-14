using GymLedger.Data;
using GymLedger.Domains.Api.Commands;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.BaseCommands;
using GymLedger.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Domains.Api.CommandHandlers
{
    public class EditSessionCommandValidatorApi : ICommandHandler<EditSessionCommandApi, ApiDataCommandResponse>
    {
        readonly ICommandHandler<EditSessionCommandApi, ApiDataCommandResponse> decorated;
        EditSessionCommandApi Command;

        public EditSessionCommandValidatorApi(ICommandHandler<EditSessionCommandApi, ApiDataCommandResponse> decorated, EditSessionCommandApi command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public ApiDataCommandResponse Execute()
        {
            Command.ValidateMe();

            return this.decorated.Execute();
        }
    }

    public class EditSessionCommandHandlerApi : ICommandHandler<EditSessionCommandApi, ApiDataCommandResponse>
    {
        readonly ICommandHandler<EditSessionCommandApi, ApiDataCommandResponse> decorated;
        EditSessionCommandApi Command;

        public EditSessionCommandHandlerApi(ICommandHandler<EditSessionCommandApi, ApiDataCommandResponse> decorated, EditSessionCommandApi command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public ApiDataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {

                // get user
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);

                var session = db.Sessions.Where(e => e.UniqueId == this.Command.View.UniqueId && e.UserId == user.Id).Include(s => s.Sets).FirstOrDefault();

                if (session == null)
                {
                    // Throw so the controller returns 400; it reports success for any returned response
                    throw new Exception("This session does not exist");
                }

                session.ExerciseId = db.Exercises.FirstOrDefault(e => e.Name == this.Command.View.Exercise && e.UserId == user.Id)?.Id ?? session.ExerciseId;

                // Sets omitted (null): leave the session's sets as they are.
                // Sets given: they become the full list, so sets not in it are deleted.
                var postedSets = this.Command.View.Sets?.Where(s => s != null).ToList();

                if (postedSets != null)
                {
                    if (!postedSets.Any())
                    {
                        throw new Exception("A session needs at least one set");
                    }

                    var postedNumbers = new HashSet<int>(postedSets.Select(s => s.SetNumber));
                    foreach (var removed in session.Sets.Where(s => !postedNumbers.Contains(s.SetNumber)).ToList())
                    {
                        db.Sets.Remove(removed);
                    }
                }

                foreach (var set in postedSets ?? Enumerable.Empty<GymLedger.Views.Areas.Ledger.SetView>())
                {
                    // Check if the set exists in the current session
                    var existingSet = session.Sets.FirstOrDefault(s => s.SetNumber == set.SetNumber);
                    if (existingSet != null)
                    {
                        // Update the existing set
                        existingSet.Reps = set.Reps;
                        existingSet.SetNumber = set.SetNumber;
                        existingSet.Weight = set.Weight;
                    }
                    else
                    {
                        // Add new set if it doesn't exist
                        var newSet = new Set
                        {
                            Reps = set.Reps,
                            SetNumber = set.SetNumber,
                            Weight = set.Weight,
                            UniqueId = Guid.NewGuid().ToString("N"), // new set: UniqueId is required and must be unique
                            SessionId = session.Id
                        };
                        session.Sets.Add(newSet);
                    }
                }

                db.SaveChanges();

                var response = new ApiDataCommandResponse();

                response.Success = true;
                response.Message = $"Session with UniqueId: {session.UniqueId} edited successfully";

                return response;
            }
        }
    }
}
