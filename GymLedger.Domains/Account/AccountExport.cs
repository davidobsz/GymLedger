using GymLedger.Data;
using GymLedger.Models.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace GymLedger.Domains.Account
{
    /// <summary>A CSV file ready to download.</summary>
    public class ExportFile
    {
        public string FileName { get; set; }
        public string ContentType { get; set; } = "text/csv";
        public byte[] Content { get; set; }
    }

    /// <summary>
    /// Lets a user download their own data as CSV: their sessions (one row per set), their one rep
    /// maxes and their cardio. Only ever reads the signed-in user's rows.
    /// </summary>
    public static class AccountExport
    {
        public const string Sessions = "sessions";
        public const string OneRepMaxes = "onerepmaxes";
        public const string Cardio = "cardio";

        public static readonly string[] Kinds = { Sessions, OneRepMaxes, Cardio };

        /// <summary>Same as Build, for the user an app access token belongs to.</summary>
        public static ExportFile BuildForToken(string token, string kind)
        {
            var user = GymLedger.Helpers.JwtAuth.JwtTokenHelper.GetUserFromToken(token);
            return Build(user?.Username, kind);
        }

        /// <summary>
        /// Builds one export for the user. kind is one of Kinds; anything else throws
        /// ArgumentException so callers can answer "not found".
        /// </summary>
        public static ExportFile Build(string username, string kind)
        {
            if (string.IsNullOrEmpty(username)) throw new UnauthorizedAccessException("Please log in again");

            kind = (kind ?? "").Trim().ToLowerInvariant();
            if (!Kinds.Contains(kind)) throw new ArgumentException("Unknown export. Choose sessions, onerepmaxes or cardio.");

            using (var db = new DataContext())
            {
                var userId = db.Users.Where(u => u.Username == username).Select(u => (int?)u.Id).FirstOrDefault();
                if (userId == null) throw new UnauthorizedAccessException("Please log in again");

                string csv;
                switch (kind)
                {
                    case Sessions: csv = SessionsCsv(db, userId.Value); break;
                    case OneRepMaxes: csv = OneRepMaxesCsv(db, userId.Value); break;
                    default: csv = CardioCsv(db, userId.Value); break;
                }

                return new ExportFile
                {
                    FileName = $"gymledger-{kind}-{DateTime.UtcNow:yyyy-MM-dd}.csv",
                    // With a byte order mark so Excel reads names with accents correctly
                    Content = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray()
                };
            }
        }

        static Dictionary<int, string> ExerciseNames(DataContext db, int userId)
        {
            return db.Exercises.AsNoTracking()
                .Where(e => e.UserId == userId)
                .Select(e => new { e.Id, e.Name })
                .ToList()
                .ToDictionary(e => e.Id, e => e.Name);
        }

        internal static string SessionsCsv(DataContext db, int userId)
        {
            var exercises = ExerciseNames(db, userId);

            var rows = (from s in db.Sessions.AsNoTracking()
                        where s.UserId == userId
                        from set in s.Sets
                        select new { s.Date, SessionId = s.Id, s.ExerciseId, set.SetNumber, set.Weight, set.Reps, set.BodyweightKg })
                       .ToList()
                       .OrderBy(r => r.Date)
                       .ThenBy(r => r.SessionId)
                       .ThenBy(r => r.SetNumber);

            var csv = new CsvBuilder("Date", "Exercise", "Set", "Weight (kg)", "Reps", "Volume (kg)", "Bodyweight (kg)");
            foreach (var r in rows)
            {
                csv.Row(
                    Date(r.Date),
                    CsvBuilder.Text(Name(exercises, r.ExerciseId)),
                    Number(r.SetNumber),
                    Number(r.Weight),
                    Number(r.Reps),
                    Number(r.Weight * r.Reps),
                    Number(r.BodyweightKg));
            }
            return csv.ToString();
        }

        internal static string OneRepMaxesCsv(DataContext db, int userId)
        {
            var exercises = ExerciseNames(db, userId);

            var rows = db.OneRepMaxes.AsNoTracking()
                .Where(o => o.UserId == userId)
                .Select(o => new { o.Date, o.ExerciseId, o.Weight, o.IncludeInGoals })
                .ToList()
                .OrderBy(o => o.Date);

            var csv = new CsvBuilder("Date", "Exercise", "One rep max (kg)", "Counts towards goals");
            foreach (var r in rows)
            {
                csv.Row(
                    Date(r.Date),
                    CsvBuilder.Text(Name(exercises, r.ExerciseId)),
                    Kg(r.Weight),
                    r.IncludeInGoals ? "Yes" : "No");
            }
            return csv.ToString();
        }

        internal static string CardioCsv(DataContext db, int userId)
        {
            // RouteJson is left out of the query: GPS routes are large and don't fit in a spreadsheet cell
            var rows = db.CardioActivities.AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.StartTime)
                .Select(c => new
                {
                    c.StartTime, c.Type, c.Name, c.DurationSeconds, c.DistanceKm, c.AvgHeartRate,
                    c.MaxHeartRate, c.ElevationGainM, c.Steps, c.IsGpsTracked, c.Notes
                })
                .ToList();

            var csv = new CsvBuilder("Start (UTC)", "Type", "Name", "Duration", "Duration (seconds)", "Distance (km)",
                "Pace (min/km)", "Average heart rate", "Max heart rate", "Elevation gain (m)", "Steps", "GPS tracked", "Notes");
            foreach (var r in rows)
            {
                string pace = "";
                if (r.DistanceKm.HasValue && r.DistanceKm.Value > 0 && r.DurationSeconds > 0)
                {
                    pace = Duration((int)Math.Round(r.DurationSeconds / r.DistanceKm.Value));
                }

                csv.Row(
                    r.StartTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    r.Type.ToString(),
                    CsvBuilder.Text(r.Name),
                    Duration(r.DurationSeconds),
                    Number(r.DurationSeconds),
                    r.DistanceKm.HasValue ? Math.Round(r.DistanceKm.Value, 3).ToString(CultureInfo.InvariantCulture) : "",
                    pace,
                    Number(r.AvgHeartRate),
                    Number(r.MaxHeartRate),
                    Number(r.ElevationGainM),
                    Number(r.Steps),
                    r.IsGpsTracked ? "Yes" : "No",
                    CsvBuilder.Text(r.Notes));
            }
            return csv.ToString();
        }

        static string Name(Dictionary<int, string> exercises, int exerciseId)
        {
            return exercises.TryGetValue(exerciseId, out var name) ? name : "";
        }

        static string Date(DateTime? date)
        {
            return date.HasValue ? date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
        }

        static string Number(int? value) => value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "";

        static string Kg(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>h:mm:ss, or m:ss under an hour.</summary>
        static string Duration(int seconds)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return t.TotalHours >= 1
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds)
                : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", t.Minutes, t.Seconds);
        }
    }

    /// <summary>Writes RFC 4180 CSV: comma separated, CRLF line ends, quoted when needed.</summary>
    public class CsvBuilder
    {
        readonly StringBuilder sb = new StringBuilder();

        public CsvBuilder(params string[] headers)
        {
            Row(headers);
        }

        public void Row(params string[] fields)
        {
            sb.Append(string.Join(",", fields.Select(Escape)));
            sb.Append("\r\n");
        }

        public override string ToString() => sb.ToString();

        public static string Escape(string field)
        {
            if (string.IsNullOrEmpty(field)) return "";
            if (field.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            {
                return "\"" + field.Replace("\"", "\"\"") + "\"";
            }
            return field;
        }

        /// <summary>
        /// For text the user typed (names, notes). A leading =, +, -, @, tab or carriage return
        /// would make a spreadsheet treat the cell as a formula, so prefix it with an apostrophe.
        /// </summary>
        public static string Text(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return "=+-@\t\r".IndexOf(value[0]) >= 0 ? "'" + value : value;
        }
    }
}
