using GymLedger.Domains.BaseCommands;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Commands
{
    public class AddCardioCommand : ICommand<DataCommandResponse>
    {
        public AddCardioView View { get; set; }
        public User UserIdentity { get; set; }

        /// <summary>Filled in by ValidateMe.</summary>
        public CardioCommandRules.Checked Checked { get; set; }

        public AddCardioCommand(AddCardioView view, HttpContextBase context)
        {
            this.View = view;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (View == null) throw new Exception("Fill in the activity details");
            Checked = CardioCommandRules.Check(View, allowRoute: true);
        }
    }

    public class EditCardioCommand : ICommand<DataCommandResponse>
    {
        public EditCardioView View { get; set; }
        public User UserIdentity { get; set; }
        public CardioCommandRules.Checked Checked { get; set; }

        public EditCardioCommand(EditCardioView view, HttpContextBase context)
        {
            this.View = view;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (View == null || string.IsNullOrEmpty(View.UniqueId)) throw new Exception("Activity not found");
            if (string.IsNullOrWhiteSpace(View.StartTimeUtc)) throw new Exception("Enter when the activity started");
            Checked = CardioCommandRules.Check(View, allowRoute: false);
        }
    }

    public class DeleteCardioCommand : ICommand<DataCommandResponse>
    {
        public string UniqueId { get; set; }
        public User UserIdentity { get; set; }

        public DeleteCardioCommand(string uniqueId, HttpContextBase context)
        {
            this.UniqueId = uniqueId;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (string.IsNullOrEmpty(UniqueId)) throw new Exception("Activity not found");
        }
    }

    public static class CardioCommandRules
    {
        public const int MaxDurationSeconds = 48 * 3600;

        /// <summary>The form, checked and tidied up.</summary>
        public class Checked
        {
            public CardioType Type;
            public string Name;
            public DateTime? StartUtc;
            public int DurationSeconds;
            public double? DistanceKm;
            public int? AvgHeartRate;
            public int? MaxHeartRate;
            public int? ElevationGainM;
            public string Notes;
            public int? Steps;
            public List<List<CardioStats.RoutePoint>> Route;
        }

        public static Checked Check(AddCardioView view, bool allowRoute)
        {
            var c = new Checked();

            CardioType type;
            if (string.IsNullOrWhiteSpace(view.Type) || !Enum.TryParse(view.Type.Trim(), true, out type) || !Enum.IsDefined(typeof(CardioType), type))
            {
                throw new Exception("Choose what kind of cardio it was");
            }
            c.Type = type;

            c.Name = Clean(view.Name);
            if (c.Name != null && c.Name.Length > 60) throw new Exception("Keep the name to 60 characters or fewer");

            c.Notes = Clean(view.Notes);
            if (c.Notes != null && c.Notes.Length > 1000) throw new Exception("Keep the notes to 1000 characters or fewer");

            int h = view.DurationHours ?? 0, m = view.DurationMinutes ?? 0, s = view.DurationSeconds ?? 0;
            if (h < 0 || m < 0 || s < 0) throw new Exception("The time can't be negative");
            long total = (long)h * 3600 + (long)m * 60 + s;
            if (total < 10) throw new Exception("Enter how long it took");
            if (total > MaxDurationSeconds) throw new Exception("Activities can be up to 48 hours long");
            c.DurationSeconds = (int)total;

            if (allowRoute && !string.IsNullOrWhiteSpace(view.RouteJson))
            {
                c.Route = CardioStats.ParseRoute(view.RouteJson);
                if (c.Route != null && c.Route.Count == 0) c.Route = null;
            }

            if (view.DistanceKm.HasValue)
            {
                if (view.DistanceKm.Value <= 0) throw new Exception("The distance has to be more than 0");
                if (view.DistanceKm.Value > 1000) throw new Exception("The distance can be up to 1000 km");
                c.DistanceKm = Math.Round(view.DistanceKm.Value, 3);
            }
            else if (c.Route != null)
            {
                double meters = CardioStats.RouteMeters(c.Route);
                if (meters > 0) c.DistanceKm = Math.Round(meters / 1000, 3);
            }

            if (c.DistanceKm.HasValue && !CardioStats.HasDistance(c.Type)) c.DistanceKm = null;

            if (c.DistanceKm.HasValue)
            {
                double speed = c.DistanceKm.Value * 1000 / c.DurationSeconds;
                if (speed > CardioStats.MaxSpeed(c.Type))
                {
                    throw new Exception("That's faster than anyone can " + Verb(c.Type) + ". Check the distance and the time.");
                }
            }

            c.AvgHeartRate = view.AvgHeartRate;
            c.MaxHeartRate = view.MaxHeartRate;
            if (c.AvgHeartRate.HasValue && (c.AvgHeartRate.Value < 30 || c.AvgHeartRate.Value > 240)) throw new Exception("Average heart rate must be between 30 and 240 bpm");
            if (c.MaxHeartRate.HasValue && (c.MaxHeartRate.Value < 40 || c.MaxHeartRate.Value > 240)) throw new Exception("Max heart rate must be between 40 and 240 bpm");
            if (c.AvgHeartRate.HasValue && c.MaxHeartRate.HasValue && c.MaxHeartRate.Value < c.AvgHeartRate.Value) throw new Exception("Max heart rate can't be lower than the average");

            c.ElevationGainM = view.ElevationGainM;
            if (c.ElevationGainM.HasValue && (c.ElevationGainM.Value < 0 || c.ElevationGainM.Value > 20000)) throw new Exception("Elevation gain must be between 0 and 20,000 m");

            c.Steps = CardioStats.HasSteps(c.Type) ? view.Steps : null;
            if (c.Steps.HasValue && (c.Steps.Value < 1 || c.Steps.Value > 200000)) throw new Exception("Steps must be between 1 and 200,000");

            c.StartUtc = ParseUtc(view.StartTimeUtc);
            if (c.StartUtc.HasValue)
            {
                if (c.StartUtc.Value > DateTime.UtcNow.AddMinutes(5)) throw new Exception("The start time can't be in the future");
                if (c.StartUtc.Value < new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc)) throw new Exception("The start time is too far in the past");
            }

            return c;
        }

        private static string Verb(CardioType type)
        {
            switch (type)
            {
                case CardioType.Run: return "run";
                case CardioType.Walk: return "walk";
                case CardioType.Cycle: return "cycle";
                case CardioType.Swim: return "swim";
                case CardioType.Row: return "row";
                case CardioType.Hike: return "hike";
                default: return "go";
            }
        }

        private static string Clean(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>An ISO 8601 time from the browser, as UTC to the second. Empty gives null.</summary>
        public static DateTime? ParseUtc(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            DateTimeOffset parsed;
            if (!DateTimeOffset.TryParse(value.Trim(), CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out parsed))
            {
                throw new Exception("The start time isn't a valid date and time");
            }
            var utc = parsed.UtcDateTime;
            return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, utc.Second, DateTimeKind.Utc);
        }
    }
}

namespace GymLedger.Domains.Areas.Ledger.Querys
{
    public class GetCardioOverviewQuery : IQuery<CardioOverviewView>
    {
        public User UserIdentity { get; set; }

        public GetCardioOverviewQuery(HttpContextBase httpContext)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
        }
    }

    public class GetCardioQuery : IQuery<CardioDetailView>
    {
        public User UserIdentity { get; set; }
        public string UniqueId { get; set; }

        public GetCardioQuery(HttpContextBase httpContext, string uniqueId)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
            this.UniqueId = uniqueId;
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (string.IsNullOrEmpty(UniqueId)) throw new Exception("Activity not found");
        }
    }
}
