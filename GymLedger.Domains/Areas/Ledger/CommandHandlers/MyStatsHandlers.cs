using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Domains.BaseCommands;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    public class SaveMyStatsCommandValidator : ICommandHandler<SaveMyStatsCommand, DataCommandResponse>
    {
        readonly ICommandHandler<SaveMyStatsCommand, DataCommandResponse> decorated;
        SaveMyStatsCommand Command;

        public SaveMyStatsCommandValidator(ICommandHandler<SaveMyStatsCommand, DataCommandResponse> decorated, SaveMyStatsCommand command)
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

    public class SaveMyStatsCommandHandler : ICommandHandler<SaveMyStatsCommand, DataCommandResponse>
    {
        SaveMyStatsCommand Command;

        public SaveMyStatsCommandHandler(ICommandHandler<SaveMyStatsCommand, DataCommandResponse> decorated, SaveMyStatsCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                if (user == null) throw new UnauthorizedAccessException("Please log in again");

                var view = this.Command.View;
                var now = DateTime.UtcNow;

                var stats = BodyStats.Load(db, user.Id);
                if (stats == null)
                {
                    stats = new UserStats { UserId = user.Id, DateAdded = now };
                    db.UserStats.Add(stats);
                }

                stats.HeightCm = view.HeightCm.HasValue ? Math.Round(view.HeightCm.Value, 1) : (double?)null;
                stats.BirthYear = view.BirthYear;
                stats.Sex = view.Sex;
                stats.TrainingDaysPerWeek = view.TrainingDaysPerWeek;
                stats.ActivityLevel = view.ActivityLevel;
                stats.RestingHeartRate = view.RestingHeartRate;
                stats.MaxHeartRate = view.MaxHeartRate;
                stats.DateModified = now;

                string message = "Stats saved";

                // A changed bodyweight is a weigh-in: it also moves your bodyweight goals
                bool weightChanged = view.WeightKg.HasValue &&
                                     (!stats.WeightKg.HasValue || Math.Abs(stats.WeightKg.Value - view.WeightKg.Value) >= 0.005);
                if (weightChanged)
                {
                    db.SaveChanges(); // so RecordWeight finds the row
                    if (BodyStats.RecordWeight(db, user.Id, view.WeightKg.Value, now) > 0)
                    {
                        message = "Stats saved, and you reached a bodyweight goal. Nice work!";
                    }
                }
                else if (!view.WeightKg.HasValue)
                {
                    stats.WeightKg = null;
                    stats.WeightDate = null;
                }

                db.SaveChanges();
                return new DataCommandResponse { Success = true, Message = message };
            }
        }
    }
}

namespace GymLedger.Domains.Areas.Ledger.QueryHandlers
{
    public class GetMyStatsQueryValidator : IQueryHandler<GetMyStatsQuery, MyStatsView>
    {
        readonly IQueryHandler<GetMyStatsQuery, MyStatsView> decorated;
        GetMyStatsQuery Query;

        public GetMyStatsQueryValidator(IQueryHandler<GetMyStatsQuery, MyStatsView> decorated, GetMyStatsQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public MyStatsView Get()
        {
            Query.ValidateMe();
            return this.decorated.Get();
        }
    }

    public class GetMyStatsQueryHandler : IQueryHandler<GetMyStatsQuery, MyStatsView>
    {
        GetMyStatsQuery Query;

        public GetMyStatsQueryHandler(GetMyStatsQuery query)
        {
            this.Query = query;
        }

        public MyStatsView Get()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);
                if (user == null) throw new UnauthorizedAccessException("Please log in again");

                var view = BodyStats.BuildView(db, user.Id, DateTime.Now.Date);
                if (this.Query.IncludeBodyweightExercises)
                {
                    view.BodyweightExercises = BodyStats.BodyweightExerciseNames(db, user.Id);
                }
                return view;
            }
        }
    }
}
