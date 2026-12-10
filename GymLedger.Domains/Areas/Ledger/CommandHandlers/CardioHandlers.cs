using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Domains.BaseCommands;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger.CommandHandlers
{
    // -----------------------------------------------------------------------
    // Add (by hand, or a finished GPS track)
    // -----------------------------------------------------------------------
    public class AddCardioCommandValidator : ICommandHandler<AddCardioCommand, DataCommandResponse>
    {
        readonly ICommandHandler<AddCardioCommand, DataCommandResponse> decorated;
        AddCardioCommand Command;

        public AddCardioCommandValidator(ICommandHandler<AddCardioCommand, DataCommandResponse> decorated, AddCardioCommand command)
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

    public class AddCardioCommandHandler : ICommandHandler<AddCardioCommand, DataCommandResponse>
    {
        AddCardioCommand Command;

        public AddCardioCommandHandler(ICommandHandler<AddCardioCommand, DataCommandResponse> decorated, AddCardioCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                if (user == null) throw new UnauthorizedAccessException("Please log in again");

                var c = this.Command.Checked;
                var now = DateTime.UtcNow;
                var activity = new CardioActivity
                {
                    UniqueId = Guid.NewGuid().ToString("N"),
                    UserId = user.Id,
                    DateAdded = now,
                    DateModified = now,
                };
                CardioWriter.Apply(activity, c);
                activity.StartTime = c.StartUtc ?? now.AddSeconds(-c.DurationSeconds);

                if (c.Route != null)
                {
                    activity.RouteJson = CardioStats.SerializeRoute(c.Route);
                    activity.IsGpsTracked = true;
                    activity.BestEfforts = CardioStats.FormatBestEfforts(CardioStats.GpsBestEfforts(c.Route, c.Type));
                }
                else
                {
                    activity.IsGpsTracked = false;
                }

                db.CardioActivities.Add(activity);
                db.SaveChanges();

                var message = CardioWriter.SavedMessage(db, user.Id, activity);
                return new DataCommandResponse { Success = true, Message = message, Data = new { UniqueId = activity.UniqueId } };
            }
        }
    }

    // -----------------------------------------------------------------------
    // Edit
    // -----------------------------------------------------------------------
    public class EditCardioCommandValidator : ICommandHandler<EditCardioCommand, DataCommandResponse>
    {
        readonly ICommandHandler<EditCardioCommand, DataCommandResponse> decorated;
        EditCardioCommand Command;

        public EditCardioCommandValidator(ICommandHandler<EditCardioCommand, DataCommandResponse> decorated, EditCardioCommand command)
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

    public class EditCardioCommandHandler : ICommandHandler<EditCardioCommand, DataCommandResponse>
    {
        EditCardioCommand Command;

        public EditCardioCommandHandler(ICommandHandler<EditCardioCommand, DataCommandResponse> decorated, EditCardioCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                var activity = user == null ? null : db.CardioActivities.SingleOrDefault(a => a.UniqueId == this.Command.View.UniqueId && a.UserId == user.Id);
                if (activity == null) throw new Exception("Activity not found");

                var c = this.Command.Checked;
                bool typeChanged = activity.Type != c.Type;
                CardioWriter.Apply(activity, c);
                activity.StartTime = c.StartUtc.Value;

                // GPS splits depend on the type's standard distances
                if (typeChanged && activity.RouteJson != null)
                {
                    activity.BestEfforts = CardioStats.FormatBestEfforts(CardioStats.GpsBestEfforts(CardioStats.ParseRoute(activity.RouteJson), c.Type));
                }

                activity.DateModified = DateTime.UtcNow;
                db.SaveChanges();

                return new DataCommandResponse { Success = true, Message = "Activity updated" };
            }
        }
    }

    // -----------------------------------------------------------------------
    // Delete
    // -----------------------------------------------------------------------
    public class DeleteCardioCommandValidator : ICommandHandler<DeleteCardioCommand, DataCommandResponse>
    {
        readonly ICommandHandler<DeleteCardioCommand, DataCommandResponse> decorated;
        DeleteCardioCommand Command;

        public DeleteCardioCommandValidator(ICommandHandler<DeleteCardioCommand, DataCommandResponse> decorated, DeleteCardioCommand command)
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

    public class DeleteCardioCommandHandler : ICommandHandler<DeleteCardioCommand, DataCommandResponse>
    {
        DeleteCardioCommand Command;

        public DeleteCardioCommandHandler(ICommandHandler<DeleteCardioCommand, DataCommandResponse> decorated, DeleteCardioCommand command)
        {
            this.Command = command;
        }

        public DataCommandResponse Execute()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Command.UserIdentity.Username);
                var activity = user == null ? null : db.CardioActivities.SingleOrDefault(a => a.UniqueId == this.Command.UniqueId && a.UserId == user.Id);
                if (activity == null) throw new Exception("Activity not found");

                db.CardioActivities.Remove(activity);
                db.SaveChanges();
                return new DataCommandResponse { Success = true, Message = "Activity deleted" };
            }
        }
    }

    internal static class CardioWriter
    {
        public static void Apply(CardioActivity activity, CardioCommandRules.Checked c)
        {
            activity.Type = c.Type;
            activity.Name = c.Name;
            activity.DurationSeconds = c.DurationSeconds;
            activity.DistanceKm = c.DistanceKm;
            activity.AvgHeartRate = c.AvgHeartRate;
            activity.MaxHeartRate = c.MaxHeartRate;
            activity.ElevationGainM = c.ElevationGainM;
            activity.Notes = c.Notes;
            activity.Steps = c.Steps;
        }

        /// <summary>"Run saved", or "Run saved. New 5K best!" when it beat an earlier effort.</summary>
        public static string SavedMessage(DataContext db, int userId, CardioActivity activity)
        {
            string label = activity.Type == CardioType.Other || activity.Type == CardioType.Elliptical ? "Activity"
                : activity.Type == CardioType.Cycle ? "Ride"
                : activity.Type.ToString();
            string message = label + " saved";
            try
            {
                var rows = CardioStats.LoadRows(db, new List<int> { userId }).Where(r => r.Type == activity.Type).ToList();
                List<string> bests;
                if (CardioStats.NewBests(rows).TryGetValue(activity.Id, out bests) && bests.Count > 0)
                {
                    message += ". New " + string.Join(", ", bests) + " best!";
                }
            }
            catch (Exception)
            {
                // Only the message; the activity is saved
            }
            return message;
        }
    }
}

namespace GymLedger.Domains.Areas.Ledger.QueryHandlers
{
    public class GetCardioOverviewQueryValidator : IQueryHandler<GetCardioOverviewQuery, CardioOverviewView>
    {
        readonly IQueryHandler<GetCardioOverviewQuery, CardioOverviewView> decorated;
        GetCardioOverviewQuery Query;

        public GetCardioOverviewQueryValidator(IQueryHandler<GetCardioOverviewQuery, CardioOverviewView> decorated, GetCardioOverviewQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public CardioOverviewView Get()
        {
            Query.ValidateMe();
            return this.decorated.Get();
        }
    }

    public class GetCardioOverviewQueryHandler : IQueryHandler<GetCardioOverviewQuery, CardioOverviewView>
    {
        GetCardioOverviewQuery Query;

        public GetCardioOverviewQueryHandler(GetCardioOverviewQuery query)
        {
            this.Query = query;
        }

        public CardioOverviewView Get()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.AsNoTracking().FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);
                if (user == null) throw new UnauthorizedAccessException("Please log in again");
                return CardioStats.BuildOverview(db, user.Id, DateTime.UtcNow);
            }
        }
    }

    public class GetCardioQueryValidator : IQueryHandler<GetCardioQuery, CardioDetailView>
    {
        readonly IQueryHandler<GetCardioQuery, CardioDetailView> decorated;
        GetCardioQuery Query;

        public GetCardioQueryValidator(IQueryHandler<GetCardioQuery, CardioDetailView> decorated, GetCardioQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public CardioDetailView Get()
        {
            Query.ValidateMe();
            return this.decorated.Get();
        }
    }

    public class GetCardioQueryHandler : IQueryHandler<GetCardioQuery, CardioDetailView>
    {
        GetCardioQuery Query;

        public GetCardioQueryHandler(GetCardioQuery query)
        {
            this.Query = query;
        }

        public CardioDetailView Get()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.AsNoTracking().FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);
                var a = user == null ? null : db.CardioActivities.AsNoTracking().SingleOrDefault(x => x.UniqueId == this.Query.UniqueId && x.UserId == user.Id);
                if (a == null) throw new Exception("Activity not found");

                var row = new CardioStats.Row
                {
                    Id = a.Id,
                    UniqueId = a.UniqueId,
                    UserId = a.UserId,
                    Type = a.Type,
                    Name = a.Name,
                    StartUtc = DateTime.SpecifyKind(a.StartTime, DateTimeKind.Utc),
                    Duration = a.DurationSeconds,
                    Km = a.DistanceKm,
                    AvgHr = a.AvgHeartRate,
                    MaxHr = a.MaxHeartRate,
                    Elevation = a.ElevationGainM,
                    Notes = a.Notes,
                    Steps = a.Steps,
                    Gps = a.IsGpsTracked,
                    HasRoute = a.RouteJson != null,
                    BestEfforts = a.BestEfforts,
                };
                var height = db.UserStats.AsNoTracking().Where(s => s.UserId == user.Id).Select(s => s.HeightCm).FirstOrDefault();
                var summary = CardioStats.ToView(row, null, height);

                return new CardioDetailView
                {
                    UniqueId = summary.UniqueId,
                    Type = summary.Type,
                    Name = summary.Name,
                    StartUtc = summary.StartUtc,
                    DurationSeconds = summary.DurationSeconds,
                    DistanceKm = summary.DistanceKm,
                    AvgHeartRate = summary.AvgHeartRate,
                    MaxHeartRate = summary.MaxHeartRate,
                    ElevationGainM = summary.ElevationGainM,
                    Notes = summary.Notes,
                    Steps = summary.Steps,
                    StepsIsEstimate = summary.StepsIsEstimate,
                    IsGpsTracked = summary.IsGpsTracked,
                    HasRoute = summary.HasRoute,
                    PaceSecondsPerKm = summary.PaceSecondsPerKm,
                    Vdot = summary.Vdot,
                    RouteJson = a.RouteJson,
                };
            }
        }
    }
}
