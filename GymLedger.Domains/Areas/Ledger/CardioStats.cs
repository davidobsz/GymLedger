using GymLedger.Data;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace GymLedger.Domains.Areas.Ledger
{
    /// <summary>
    /// Cardio maths: GPS routes, best efforts over standard distances and the VO2 max estimates.
    ///
    /// VO2 max can only be measured in a lab, so everything here is an estimate:
    ///  - Runs: Jack Daniels' VDOT (Daniels and Gilbert, "Oxygen Power", 1979), worked out from the
    ///    time over a distance. The best run (or GPS split) in the last 12 weeks counts, because easy
    ///    runs say little about your top end.
    ///  - Heart rate: Uth et al. (2004), VO2 max = 15.3 x max HR / resting HR. Needs a resting heart
    ///    rate in My Stats; max HR comes from My Stats, the highest one logged, or 208 - 0.7 x age (Tanaka).
    /// </summary>
    public static class CardioStats
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>How far back the VO2 max estimate looks for your best run.</summary>
        public const int Vo2WindowDays = 84;

        /// <summary>Points kept in a saved route. The tracker thins a route out long before this.</summary>
        public const int MaxRoutePoints = 20000;

        public class Distance
        {
            /// <summary>Key, in whole metres (the mile is 1609).</summary>
            public int Key;
            public double Meters;
            public string Label;

            public Distance(int key, double meters, string label)
            {
                Key = key;
                Meters = meters;
                Label = label;
            }
        }

        private static readonly Distance[] FootDistances =
        {
            new Distance(1000, 1000, "1K"),
            new Distance(1609, 1609.344, "1 mile"),
            new Distance(5000, 5000, "5K"),
            new Distance(10000, 10000, "10K"),
            new Distance(21098, 21097.5, "Half marathon"),
            new Distance(42195, 42195, "Marathon"),
        };

        private static readonly Distance[] CycleDistances =
        {
            new Distance(10000, 10000, "10 km"),
            new Distance(20000, 20000, "20 km"),
            new Distance(40000, 40000, "40 km"),
            new Distance(100000, 100000, "100 km"),
        };

        private static readonly Distance[] SwimDistances =
        {
            new Distance(100, 100, "100 m"),
            new Distance(400, 400, "400 m"),
            new Distance(1000, 1000, "1 km"),
            new Distance(1500, 1500, "1.5 km"),
            new Distance(3800, 3800, "3.8 km"),
        };

        private static readonly Distance[] RowDistances =
        {
            new Distance(500, 500, "500 m"),
            new Distance(2000, 2000, "2 km"),
            new Distance(5000, 5000, "5 km"),
            new Distance(10000, 10000, "10 km"),
        };

        /// <summary>The standard distances best efforts are kept for. Elliptical and other: none.</summary>
        public static Distance[] DistancesFor(CardioType type)
        {
            switch (type)
            {
                case CardioType.Run:
                case CardioType.Walk:
                case CardioType.Hike:
                    return FootDistances;
                case CardioType.Cycle: return CycleDistances;
                case CardioType.Swim: return SwimDistances;
                case CardioType.Row: return RowDistances;
                default: return new Distance[0];
            }
        }

        /// <summary>Fastest believable speed in m/s, so a GPS jump doesn't become a world record.</summary>
        public static double MaxSpeed(CardioType type)
        {
            switch (type)
            {
                case CardioType.Run: return 11;   // ~2:30 per km, faster than any 1K world record pace
                case CardioType.Walk: return 4;
                case CardioType.Hike: return 6;
                case CardioType.Cycle: return 28; // ~100 km/h downhill
                case CardioType.Swim: return 2.5;
                case CardioType.Row: return 7;
                default: return 15;
            }
        }

        public static bool HasDistance(CardioType type)
        {
            return type != CardioType.Elliptical;
        }

        // -------------------------------------------------------------------
        // GPS routes
        // -------------------------------------------------------------------

        public struct RoutePoint
        {
            public double Lat;
            public double Lng;

            /// <summary>Moving seconds since the start.</summary>
            public double T;
        }

        /// <summary>
        /// Reads "[[[lat,lng,t],...],[...]]" (segments of points). Throws with a friendly message when
        /// it isn't that shape. Empty segments are dropped. Returns null for an empty value.
        /// </summary>
        public static List<List<RoutePoint>> ParseRoute(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;

            var segments = new List<List<RoutePoint>>();
            int i = 0, n = json.Length;
            int total = 0;

            Action<char> expect = c =>
            {
                SkipSpace(json, ref i);
                if (i >= n || json[i] != c) throw new Exception("The GPS route couldn't be read");
                i++;
            };

            expect('[');
            SkipSpace(json, ref i);
            if (i < n && json[i] == ']') { i++; return segments; }

            while (true)
            {
                expect('[');
                var segment = new List<RoutePoint>();
                SkipSpace(json, ref i);
                if (i < n && json[i] == ']')
                {
                    i++;
                }
                else
                {
                    while (true)
                    {
                        expect('[');
                        double lat = ReadNumber(json, ref i);
                        expect(',');
                        double lng = ReadNumber(json, ref i);
                        expect(',');
                        double t = ReadNumber(json, ref i);
                        expect(']');

                        if (lat < -90 || lat > 90 || lng < -180 || lng > 180 || t < 0 || t > 7 * 86400)
                            throw new Exception("The GPS route has a point that isn't on the map");
                        if (++total > MaxRoutePoints) throw new Exception("The GPS route is too long to save");

                        segment.Add(new RoutePoint { Lat = lat, Lng = lng, T = t });

                        SkipSpace(json, ref i);
                        if (i < n && json[i] == ',') { i++; continue; }
                        expect(']');
                        break;
                    }
                }
                if (segment.Count > 0) segments.Add(segment);

                SkipSpace(json, ref i);
                if (i < n && json[i] == ',') { i++; continue; }
                expect(']');
                break;
            }

            SkipSpace(json, ref i);
            if (i != n) throw new Exception("The GPS route couldn't be read");
            return segments;
        }

        private static void SkipSpace(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        private static double ReadNumber(string s, ref int i)
        {
            SkipSpace(s, ref i);
            int start = i;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '-' || s[i] == '+' || s[i] == '.' || s[i] == 'e' || s[i] == 'E')) i++;
            double value;
            if (i == start || !double.TryParse(s.Substring(start, i - start), NumberStyles.Float, Inv, out value) || double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new Exception("The GPS route couldn't be read");
            }
            return value;
        }

        /// <summary>Compact JSON: 5 decimal places (about 1 m) and whole seconds.</summary>
        public static string SerializeRoute(List<List<RoutePoint>> route)
        {
            if (route == null || route.Count == 0) return null;
            var sb = new StringBuilder();
            sb.Append('[');
            for (int s = 0; s < route.Count; s++)
            {
                if (s > 0) sb.Append(',');
                sb.Append('[');
                for (int p = 0; p < route[s].Count; p++)
                {
                    if (p > 0) sb.Append(',');
                    var pt = route[s][p];
                    sb.Append('[')
                      .Append(Math.Round(pt.Lat, 5).ToString("0.#####", Inv)).Append(',')
                      .Append(Math.Round(pt.Lng, 5).ToString("0.#####", Inv)).Append(',')
                      .Append(Math.Round(pt.T).ToString("0", Inv))
                      .Append(']');
                }
                sb.Append(']');
            }
            sb.Append(']');
            return sb.ToString();
        }

        /// <summary>Great-circle distance in metres.</summary>
        public static double Meters(RoutePoint a, RoutePoint b)
        {
            const double R = 6371008.8;
            double dLat = (b.Lat - a.Lat) * Math.PI / 180;
            double dLng = (b.Lng - a.Lng) * Math.PI / 180;
            double lat1 = a.Lat * Math.PI / 180, lat2 = b.Lat * Math.PI / 180;
            double h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
            return 2 * R * Math.Asin(Math.Min(1, Math.Sqrt(h)));
        }

        /// <summary>Total distance in metres. Gaps between segments (while paused) don't count.</summary>
        public static double RouteMeters(List<List<RoutePoint>> route)
        {
            double total = 0;
            if (route == null) return 0;
            foreach (var segment in route)
            {
                for (int p = 1; p < segment.Count; p++) total += Meters(segment[p - 1], segment[p]);
            }
            return total;
        }

        /// <summary>
        /// Fastest time over each standard distance anywhere in the route (a sliding window over the
        /// cumulative distance and moving time). Distances the route doesn't cover are left out.
        /// </summary>
        public static Dictionary<int, double> GpsBestEfforts(List<List<RoutePoint>> route, CardioType type)
        {
            var result = new Dictionary<int, double>();
            if (route == null) return result;

            var dist = new List<double>();
            var time = new List<double>();
            double cum = 0;
            foreach (var segment in route)
            {
                for (int p = 0; p < segment.Count; p++)
                {
                    if (p > 0) cum += Meters(segment[p - 1], segment[p]);
                    dist.Add(cum);
                    time.Add(segment[p].T);
                }
            }
            int n = dist.Count;
            if (n < 2) return result;

            double maxSpeed = MaxSpeed(type);
            foreach (var d in DistancesFor(type))
            {
                if (cum < d.Meters) continue;

                double best = double.MaxValue;
                int i = 0;
                for (int j = 1; j < n; j++)
                {
                    // Move the start up while the window would still cover the distance
                    while (i + 1 < j && dist[j] - dist[i + 1] >= d.Meters) i++;
                    double covered = dist[j] - dist[i];
                    if (covered < d.Meters) continue;

                    double seconds = (time[j] - time[i]) * d.Meters / covered;
                    if (seconds <= 0 || d.Meters / seconds > maxSpeed) continue;
                    if (seconds < best) best = seconds;
                }

                if (best < double.MaxValue) result[d.Key] = Math.Round(best, 1);
            }
            return result;
        }

        public static string FormatBestEfforts(Dictionary<int, double> efforts)
        {
            if (efforts == null || efforts.Count == 0) return null;
            return string.Join(";", efforts.OrderBy(e => e.Key).Select(e => e.Key.ToString(Inv) + "=" + e.Value.ToString("0.#", Inv)));
        }

        public static Dictionary<int, double> ParseBestEfforts(string value)
        {
            var result = new Dictionary<int, double>();
            if (string.IsNullOrWhiteSpace(value)) return result;
            foreach (var pair in value.Split(';'))
            {
                var parts = pair.Split('=');
                int key;
                double seconds;
                if (parts.Length == 2 && int.TryParse(parts[0], NumberStyles.Integer, Inv, out key) &&
                    double.TryParse(parts[1], NumberStyles.Float, Inv, out seconds) && seconds > 0)
                {
                    result[key] = seconds;
                }
            }
            return result;
        }

        // -------------------------------------------------------------------
        // VO2 max
        // -------------------------------------------------------------------

        /// <summary>
        /// Daniels VDOT for a run of <paramref name="meters"/> in <paramref name="seconds"/>. Null outside
        /// the range the formula was fitted on (1.5 km or more, 3.5 minutes to 5 hours) or for silly results.
        /// </summary>
        public static double? Vdot(double meters, double seconds)
        {
            if (meters < 1500 || seconds < 210 || seconds > 5 * 3600) return null;
            double t = seconds / 60.0;   // minutes
            double v = meters / t;       // metres per minute
            double percentMax = 0.8 + 0.1894393 * Math.Exp(-0.012778 * t) + 0.2989558 * Math.Exp(-0.1932605 * t);
            double vo2 = -4.60 + 0.182258 * v + 0.000104 * v * v;
            double vdot = vo2 / percentMax;
            if (vdot < 15 || vdot > 90) return null;
            return Math.Round(vdot, 1);
        }

        /// <summary>The time a VDOT predicts for a distance (Daniels' equivalent race times), in seconds.</summary>
        public static double? PredictSeconds(double vdot, double meters)
        {
            if (vdot <= 0 || meters < 1000) return null;
            // VDOT falls as the time grows, so bisect on the time
            double lo = 60, hi = 10 * 3600;
            for (int k = 0; k < 60; k++)
            {
                double mid = (lo + hi) / 2;
                double t = mid / 60.0, v = meters / t;
                double percentMax = 0.8 + 0.1894393 * Math.Exp(-0.012778 * t) + 0.2989558 * Math.Exp(-0.1932605 * t);
                double value = (-4.60 + 0.182258 * v + 0.000104 * v * v) / percentMax;
                if (value > vdot) lo = mid; else hi = mid;
            }
            return Math.Round((lo + hi) / 2);
        }

        /// <summary>Tanaka et al. (2001): 208 - 0.7 x age.</summary>
        public static int AgeMaxHeartRate(int age)
        {
            return (int)Math.Round(208 - 0.7 * age);
        }

        // -------------------------------------------------------------------
        // Loading and building the page
        // -------------------------------------------------------------------

        /// <summary>One activity without its route, as loaded for lists and stats.</summary>
        public class Row
        {
            public int Id;
            public string UniqueId;
            public int UserId;
            public CardioType Type;
            public string Name;
            public DateTime StartUtc;
            public int Duration;
            public double? Km;
            public int? AvgHr;
            public int? MaxHr;
            public int? Elevation;
            public string Notes;
            public int? Steps;
            public bool Gps;
            public bool HasRoute;
            public string BestEfforts;
        }

        public static List<Row> LoadRows(DataContext db, List<int> userIds)
        {
            return db.CardioActivities.AsNoTracking()
                .Where(c => userIds.Contains(c.UserId))
                .Select(c => new
                {
                    c.Id, c.UniqueId, c.UserId, c.Type, c.Name, c.StartTime, c.DurationSeconds, c.DistanceKm,
                    c.AvgHeartRate, c.MaxHeartRate, c.ElevationGainM, c.Notes, c.Steps, c.IsGpsTracked,
                    HasRoute = c.RouteJson != null, c.BestEfforts
                })
                .ToList()
                .Select(c => new Row
                {
                    Id = c.Id,
                    UniqueId = c.UniqueId,
                    UserId = c.UserId,
                    Type = c.Type,
                    Name = c.Name,
                    StartUtc = DateTime.SpecifyKind(c.StartTime, DateTimeKind.Utc),
                    Duration = c.DurationSeconds,
                    Km = c.DistanceKm,
                    AvgHr = c.AvgHeartRate,
                    MaxHr = c.MaxHeartRate,
                    Elevation = c.ElevationGainM,
                    Notes = c.Notes,
                    Steps = c.Steps,
                    Gps = c.IsGpsTracked,
                    HasRoute = c.HasRoute,
                    BestEfforts = c.BestEfforts,
                })
                .OrderBy(c => c.StartUtc).ThenBy(c => c.Id)
                .ToList();
        }

        public class Effort
        {
            public double Seconds;
            public bool IsEstimate;
        }

        /// <summary>
        /// This activity's time over each standard distance for its type. GPS splits when the route has
        /// them; otherwise a manual entry close to the distance (98% to 110% of it) counts, its time
        /// scaled to the exact distance.
        /// </summary>
        public static Dictionary<int, Effort> Efforts(Row row)
        {
            var result = new Dictionary<int, Effort>();
            var gps = ParseBestEfforts(row.BestEfforts);
            double meters = (row.Km ?? 0) * 1000;
            double maxSpeed = MaxSpeed(row.Type);

            foreach (var d in DistancesFor(row.Type))
            {
                double split;
                if (gps.TryGetValue(d.Key, out split))
                {
                    result[d.Key] = new Effort { Seconds = split };
                    continue;
                }
                if (meters >= d.Meters * 0.98 && meters <= d.Meters * 1.10 && row.Duration > 0)
                {
                    double seconds = row.Duration * d.Meters / meters;
                    if (d.Meters / seconds > maxSpeed) continue;
                    result[d.Key] = new Effort { Seconds = Math.Round(seconds, 1), IsEstimate = Math.Abs(meters - d.Meters) / d.Meters > 0.01 };
                }
            }
            return result;
        }

        /// <summary>The run's VDOT: the whole run, or its best GPS split if that's higher.</summary>
        public static double? RunVdot(Row row, Dictionary<int, Effort> efforts, out string from)
        {
            from = null;
            if (row.Type != CardioType.Run) return null;

            double? best = row.Km.HasValue ? Vdot(row.Km.Value * 1000, row.Duration) : null;
            if (best.HasValue) from = Km(row.Km.Value) + " run in " + Clock(row.Duration);

            foreach (var d in FootDistances)
            {
                Effort effort;
                if (!efforts.TryGetValue(d.Key, out effort) || effort.IsEstimate) continue;
                var v = Vdot(d.Meters, effort.Seconds);
                if (v.HasValue && (!best.HasValue || v.Value > best.Value + 0.05))
                {
                    best = v;
                    from = d.Label + " split in " + Clock(effort.Seconds);
                }
            }
            return best;
        }

        /// <summary>Per activity (by id), the standard distances it set a new best on, beating an earlier effort.</summary>
        public static Dictionary<int, List<string>> NewBests(IEnumerable<Row> rowsOldestFirst)
        {
            var result = new Dictionary<int, List<string>>();
            var bestSoFar = new Dictionary<string, double>(); // "userId|type|metres" -> seconds

            foreach (var row in rowsOldestFirst)
            {
                var efforts = Efforts(row);
                foreach (var d in DistancesFor(row.Type))
                {
                    Effort effort;
                    if (!efforts.TryGetValue(d.Key, out effort)) continue;
                    string key = row.UserId + "|" + (int)row.Type + "|" + d.Key;
                    double previous;
                    if (bestSoFar.TryGetValue(key, out previous))
                    {
                        if (effort.Seconds < previous - 0.05)
                        {
                            if (!result.ContainsKey(row.Id)) result[row.Id] = new List<string>();
                            result[row.Id].Add(d.Label);
                            bestSoFar[key] = effort.Seconds;
                        }
                    }
                    else
                    {
                        bestSoFar[key] = effort.Seconds;
                    }
                }
            }
            return result;
        }

        // -------------------------------------------------------------------
        // Steps
        // -------------------------------------------------------------------

        /// <summary>Walks, hikes and runs have steps; other cardio doesn't.</summary>
        public static bool HasSteps(CardioType type)
        {
            return type == CardioType.Walk || type == CardioType.Hike || type == CardioType.Run;
        }

        /// <summary>
        /// The activity's steps: typed in, or estimated from distance and height when left empty.
        /// Stride length is about 41.5% of height walking and 65% running; without a height it
        /// falls back to an average adult stride (0.72 m walking, 1.1 m running).
        /// </summary>
        public static int? Steps(Row row, double? heightCm, out bool isEstimate)
        {
            isEstimate = false;
            if (!HasSteps(row.Type)) return null;
            if (row.Steps.HasValue) return row.Steps;
            if (!row.Km.HasValue || row.Km.Value <= 0) return null;

            bool running = row.Type == CardioType.Run;
            double stride = heightCm.HasValue && heightCm.Value >= 100 && heightCm.Value <= 250
                ? heightCm.Value / 100.0 * (running ? 0.65 : 0.415)
                : (running ? 1.1 : 0.72);
            isEstimate = true;
            return (int)Math.Round(row.Km.Value * 1000 / stride);
        }

        public static CardioActivityView ToView(Row row, Dictionary<int, List<string>> newBests = null, double? heightCm = null)
        {
            var efforts = Efforts(row);
            string from;
            List<string> bests;
            bool stepsEstimate;
            int? steps = Steps(row, heightCm, out stepsEstimate);
            return new CardioActivityView
            {
                UniqueId = row.UniqueId,
                Type = row.Type.ToString(),
                Name = row.Name,
                StartUtc = Iso(row.StartUtc),
                DurationSeconds = row.Duration,
                DistanceKm = row.Km,
                AvgHeartRate = row.AvgHr,
                MaxHeartRate = row.MaxHr,
                ElevationGainM = row.Elevation,
                Notes = row.Notes,
                Steps = steps,
                StepsIsEstimate = stepsEstimate,
                IsGpsTracked = row.Gps,
                HasRoute = row.HasRoute,
                PaceSecondsPerKm = row.Km.HasValue && row.Km.Value > 0 ? Math.Round(row.Duration / row.Km.Value, 1) : (double?)null,
                Vdot = RunVdot(row, efforts, out from),
                NewBests = newBests != null && newBests.TryGetValue(row.Id, out bests) ? bests : new List<string>(),
            };
        }

        public static CardioOverviewView BuildOverview(DataContext db, int userId, DateTime nowUtc)
        {
            var view = new CardioOverviewView();
            var rows = LoadRows(db, new List<int> { userId });
            var newBests = NewBests(rows);
            var stats = db.UserStats.AsNoTracking().FirstOrDefault(s => s.UserId == userId);

            view.Activities = rows.AsEnumerable().Reverse().Select(r => ToView(r, newBests, stats?.HeightCm)).ToList();

            // Best efforts, per type the user has done
            foreach (var type in rows.Select(r => r.Type).Distinct().OrderBy(t => (int)t))
            {
                var distances = DistancesFor(type);
                if (distances.Length == 0) continue;

                var group = new CardioBestEffortGroupView { Type = type.ToString() };
                var mine = rows.Where(r => r.Type == type).ToList();
                var efforts = mine.Select(r => new { Row = r, Efforts = Efforts(r) }).ToList();

                foreach (var d in distances)
                {
                    var effort = new CardioBestEffortView { Meters = d.Key, Label = d.Label };
                    foreach (var e in efforts)
                    {
                        Effort one;
                        if (!e.Efforts.TryGetValue(d.Key, out one)) continue;
                        effort.History.Add(new CardioEffortPointView { StartUtc = Iso(e.Row.StartUtc), Seconds = one.Seconds, ActivityId = e.Row.UniqueId, IsEstimate = one.IsEstimate });
                        if (!effort.BestSeconds.HasValue || one.Seconds < effort.BestSeconds.Value)
                        {
                            effort.BestSeconds = one.Seconds;
                            effort.BestStartUtc = Iso(e.Row.StartUtc);
                            effort.BestActivityId = e.Row.UniqueId;
                            effort.BestIsEstimate = one.IsEstimate;
                        }
                    }
                    group.Efforts.Add(effort);
                }

                if (group.Efforts.Any(e => e.BestSeconds.HasValue)) view.BestEfforts.Add(group);
            }

            // VDOT: the best run in a rolling 12 week window
            var runs = new List<KeyValuePair<Row, double>>();
            var runFrom = new Dictionary<int, string>();
            foreach (var row in rows.Where(r => r.Type == CardioType.Run))
            {
                string from;
                var v = RunVdot(row, Efforts(row), out from);
                if (!v.HasValue) continue;
                runs.Add(new KeyValuePair<Row, double>(row, v.Value));
                runFrom[row.Id] = from;
            }

            foreach (var run in runs)
            {
                var windowStart = run.Key.StartUtc.AddDays(-Vo2WindowDays);
                double best = runs.Where(r => r.Key.StartUtc > windowStart && r.Key.StartUtc <= run.Key.StartUtc).Max(r => r.Value);
                view.Vo2History.Add(new CardioVo2PointView { StartUtc = Iso(run.Key.StartUtc), Value = best });
            }

            var vo2 = view.Vo2Max;
            if (runs.Count > 0)
            {
                var since = nowUtc.AddDays(-Vo2WindowDays);
                var recent = runs.Where(r => r.Key.StartUtc > since).ToList();
                vo2.VdotIsOld = recent.Count == 0;
                if (recent.Count == 0)
                {
                    // Nothing recent: the best of the 12 weeks up to the last run
                    var lastStart = runs.Last().Key.StartUtc;
                    recent = runs.Where(r => r.Key.StartUtc > lastStart.AddDays(-Vo2WindowDays)).ToList();
                }
                var top = recent.OrderByDescending(r => r.Value).ThenByDescending(r => r.Key.StartUtc).First();
                vo2.Vdot = top.Value;
                vo2.VdotActivityId = top.Key.UniqueId;
                vo2.VdotStartUtc = Iso(top.Key.StartUtc);
                vo2.VdotFrom = runFrom[top.Key.Id];
            }

            // Heart rate ratio
            var age = BodyStats.Age(stats, DateTime.Now.Date);
            vo2.Age = age;
            vo2.RestingHeartRate = stats?.RestingHeartRate;

            int? loggedMax = rows.Where(r => r.MaxHr.HasValue).Select(r => r.MaxHr).DefaultIfEmpty(null).Max();
            if (stats != null && stats.MaxHeartRate.HasValue)
            {
                vo2.MaxHeartRate = stats.MaxHeartRate;
                vo2.MaxHeartRateSource = "My Stats";
            }
            else if (loggedMax.HasValue && (!age.HasValue || loggedMax.Value > AgeMaxHeartRate(age.Value)))
            {
                vo2.MaxHeartRate = loggedMax;
                vo2.MaxHeartRateSource = "your cardio log";
            }
            else if (age.HasValue)
            {
                vo2.MaxHeartRate = AgeMaxHeartRate(age.Value);
                vo2.MaxHeartRateSource = "your age";
            }

            if (!vo2.RestingHeartRate.HasValue)
            {
                vo2.HeartRateMissing = "Add your resting heart rate in My Stats";
            }
            else if (!vo2.MaxHeartRate.HasValue)
            {
                vo2.HeartRateMissing = "Add your year of birth or max heart rate in My Stats";
            }
            else if (vo2.MaxHeartRate.Value > vo2.RestingHeartRate.Value)
            {
                vo2.HeartRateEstimate = Math.Round(15.3 * vo2.MaxHeartRate.Value / vo2.RestingHeartRate.Value, 1);
            }

            if (vo2.Vdot.HasValue)
            {
                vo2.Estimate = vo2.Vdot;
                vo2.Method = "vdot";
            }
            else if (vo2.HeartRateEstimate.HasValue)
            {
                vo2.Estimate = vo2.HeartRateEstimate;
                vo2.Method = "heartRate";
            }

            // Race times the VDOT predicts
            if (vo2.Vdot.HasValue)
            {
                var running = view.BestEfforts.FirstOrDefault(g => g.Type == CardioType.Run.ToString());
                if (running != null)
                {
                    foreach (var effort in running.Efforts)
                    {
                        var d = FootDistances.First(x => x.Key == effort.Meters);
                        if (d.Meters >= 1500) effort.PredictedSeconds = PredictSeconds(vo2.Vdot.Value, d.Meters);
                    }
                }
            }

            return view;
        }

        // -------------------------------------------------------------------
        // Text
        // -------------------------------------------------------------------

        public static string Iso(DateTime utc)
        {
            return utc.ToString("yyyy-MM-ddTHH:mm:ss", Inv) + "Z";
        }

        /// <summary>"5.2 km", "12 km", "800 m".</summary>
        public static string Km(double km)
        {
            if (km < 1) return Math.Round(km * 1000).ToString("0", Inv) + " m";
            return Math.Round(km, km >= 100 ? 0 : 2).ToString(km >= 100 ? "0" : "0.0#", Inv) + " km";
        }

        /// <summary>"1:02:03", "28:14", "0:45".</summary>
        public static string Clock(double seconds)
        {
            int total = (int)Math.Round(seconds);
            int h = total / 3600, m = (total % 3600) / 60, s = total % 60;
            return h > 0 ? h + ":" + m.ToString("00") + ":" + s.ToString("00") : m + ":" + s.ToString("00");
        }

        /// <summary>Pace or speed, whichever suits the type: "5:26 /km", "24.3 km/h", "2:05 /100 m".</summary>
        public static string PaceText(CardioType type, int seconds, double? km)
        {
            if (!km.HasValue || km.Value <= 0 || seconds <= 0) return null;
            switch (type)
            {
                case CardioType.Cycle:
                    return (km.Value / (seconds / 3600.0)).ToString("0.0", Inv) + " km/h";
                case CardioType.Swim:
                    return Clock(seconds / (km.Value * 10)) + " /100 m";
                case CardioType.Row:
                    return Clock(seconds / (km.Value * 2)) + " /500 m";
                default:
                    return Clock(seconds / km.Value) + " /km";
            }
        }

        /// <summary>"Ran 5.2 km", "Cycled 20 km", "30 min on the elliptical".</summary>
        public static string Headline(CardioType type, int seconds, double? km)
        {
            string distance = km.HasValue && km.Value > 0 ? " " + Km(km.Value) : "";
            switch (type)
            {
                case CardioType.Run: return "Ran" + distance;
                case CardioType.Walk: return "Walked" + distance;
                case CardioType.Cycle: return "Cycled" + distance;
                case CardioType.Swim: return "Swam" + distance;
                case CardioType.Row: return "Rowed" + distance;
                case CardioType.Hike: return "Hiked" + distance;
                case CardioType.Elliptical: return Minutes(seconds) + " on the elliptical";
                default: return distance.Length > 0 ? "Cardio," + distance : Minutes(seconds) + " of cardio";
            }
        }

        private static string Minutes(int seconds)
        {
            int minutes = Math.Max(1, (int)Math.Round(seconds / 60.0));
            return minutes < 60 ? minutes + " min" : (minutes / 60) + "h" + (minutes % 60 > 0 ? " " + (minutes % 60) + "m" : "");
        }
    }
}
