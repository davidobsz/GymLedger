using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.BaseCommands;
using GymLedger.Helpers.CookieAuth;
using GymLedger.Models.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Security;
using System.Web;
using System.Data.Entity.Validation;
using GymLedger.Models;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    public class AddSessionCommandValidator : ICommandHandler<AddSessionCommand, DataCommandResponse>
    {
        readonly ICommandHandler<AddSessionCommand, DataCommandResponse> decorated;
        AddSessionCommand Command;

        public AddSessionCommandValidator(ICommandHandler<AddSessionCommand, DataCommandResponse> decorated, AddSessionCommand command)
        {
            this.decorated = decorated;
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            Command.ValidateMe();
            using (DataContext db = new DataContext())
            {



            }

            return this.decorated.Execute();
        }
    }

    public class AddSessionCommandHandler : ICommandHandler<AddSessionCommand, DataCommandResponse>
    {
        readonly ICommandHandler<AddSessionCommand, DataCommandResponse> decorated;
        AddSessionCommand Command;

        public AddSessionCommandHandler(ICommandHandler<AddSessionCommand, DataCommandResponse> decorated, AddSessionCommand command)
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

                var view = this.Command.View;
                var exerciseEntity = db.Exercises.FirstOrDefault(e => e.Name == this.Command.View.ExerciseName && e.UserId == user.Id);
                if (exerciseEntity == null) throw new Exception("Pick an exercise from your list");
                var exerciseId = exerciseEntity.Id;

                Session exercise = new Session
                {
                    UniqueId = Guid.NewGuid().ToString("N"),
                    UserId = user.Id,
                    User = user,
                    Date = this.Command.View.Date,
                    DateAdded = DateTime.UtcNow,
                    DateModified = DateTime.UtcNow,
                    ExerciseId = exerciseId
                };

                List<Set> sets = new List<Set>();

                // Bodyweight exercise: each set's load is your bodyweight (saved on the set) plus any extra weight
                int? bodyweight = null;
                if (view.UseBodyweight)
                {
                    bodyweight = BodyStats.BodyweightForSets(db, user.Id);
                    if (!bodyweight.HasValue) throw new Exception(BodyStats.NoBodyweightMessage);
                }

                foreach( var set in this.Command.View.Sets ?? new List<GymLedger.Views.Areas.Ledger.SetViewModel>())
                {
                    if (set == null) continue;
                    int extra = view.UseBodyweight && !view.AddExtraWeight ? 0 : set.Weight;

                    Set setModel = new Set
                    {
                        UniqueId = Guid.NewGuid().ToString("N"),
                        Reps = set.Reps,
                        SetNumber = set.SetNumber,
                        Weight = (bodyweight ?? 0) + extra,
                        BodyweightKg = bodyweight,
                        SessionId = exercise.Id,
                        DateAdded = DateTime.UtcNow,
                        DateModified= DateTime.UtcNow,
                        
                    };
                    sets.Add(setModel);
                }

                if (sets.Count == 0) throw new Exception("A session needs at least one set");

                exercise.Sets = sets;


                db.Sessions.Add(exercise);
                db.SaveChanges();

                var response = new DataCommandResponse();

                response.Success = true;
                response.Message = "Session added successfully";

                // Celebrate a new personal best (the toast shows the text; the feed marks it with a PR badge)
                var record = PersonalRecords.CheckSaved(db, user.Id, exerciseId, exercise.Id, exerciseEntity.Name);
                if (record != null)
                {
                    response.Message = record.Text;
                    response.Data = record;
                }

                return response;
            }
        }
    }
}
