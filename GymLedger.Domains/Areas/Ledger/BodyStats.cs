using GymLedger.Data;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger
{
    /// <summary>
    /// My Stats: bodyweight for bodyweight sets, the calorie estimate for bodyweight goals and the
    /// weekly training plan. Everything here is the user's own; friends get none of it.
    /// </summary>
    public static class BodyStats
    {
        /// <summary>Rough energy in one kg of bodyweight change.</summary>
        public const double KcalPerKg = 7700;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static UserStats Load(DataContext db, int userId)
        {
            return db.UserStats.FirstOrDefault(s => s.UserId == userId);
        }

        /// <summary>Your bodyweight in whole kg for a bodyweight set, or null when My Stats has none.</summary>
        public static int? BodyweightForSets(DataContext db, int userId)
        {
            var weight = db.UserStats.AsNoTracking().Where(s => s.UserId == userId).Select(s => s.WeightKg).FirstOrDefault();
            return weight.HasValue ? (int?)(int)Math.Round(weight.Value, MidpointRounding.AwayFromZero) : null;
        }

        public const string NoBodyweightMessage = "Add your bodyweight in My Stats first, so bodyweight sets can count it";

        /// <summary>
        /// A new weigh-in: saves it to My Stats and to every bodyweight goal that isn't achieved yet,
        /// marking goals achieved when it reaches them. Skips <paramref name="skipGoalId"/> (a goal the
        /// caller already updated). The caller saves. Returns how many goals it marked achieved.
        /// </summary>
        public static int RecordWeight(DataContext db, int userId, double weightKg, DateTime nowUtc, int? skipGoalId = null)
        {
            int achieved = 0;
            weightKg = Math.Round(weightKg, 2);

            var stats = Load(db, userId);
            if (stats == null)
            {
                stats = new UserStats { UserId = userId, DateAdded = nowUtc };
                db.UserStats.Add(stats);
            }
            stats.WeightKg = weightKg;
            stats.WeightDate = nowUtc;
            stats.DateModified = nowUtc;

            var goals = db.Goals.Where(g => g.UserId == userId && g.GoalType == GoalType.Bodyweight && g.AchievedDate == null).ToList();
            foreach (var goal in goals)
            {
                if (skipGoalId.HasValue && goal.Id == skipGoalId.Value) continue;

                goal.CurrentValue = weightKg;
                goal.CurrentValueDate = nowUtc;
                goal.DateModified = nowUtc;
                if (GoalProgress.BodyweightReached(goal, weightKg))
                {
                    goal.AchievedDate = nowUtc;
                    achieved++;
                }
            }

            return achieved;
        }

        public static int? Age(UserStats stats, DateTime today)
        {
            if (stats == null || !stats.BirthYear.HasValue) return null;
            return today.Year - stats.BirthYear.Value;
        }

        /// <summary>Mifflin-St Jeor. Without a sex, the average of the male and female constants.</summary>
        public static double? Bmr(UserStats stats, double weightKg, DateTime today)
        {
            var age = Age(stats, today);
            if (stats == null || !stats.HeightCm.HasValue || !age.HasValue) return null;

            double constant = stats.Sex == Sex.Male ? 5 : stats.Sex == Sex.Female ? -161 : -78;
            return 10 * weightKg + 6.25 * stats.HeightCm.Value - 5 * age.Value + constant;
        }

        /// <summary>Activity multiplier. Not set: guessed from the planned training days (guessed = true).</summary>
        public static double ActivityFactor(UserStats stats, out bool guessed)
        {
            guessed = false;
            switch (stats == null ? ActivityLevel.NotSet : stats.ActivityLevel)
            {
                case ActivityLevel.Sedentary: return 1.2;
                case ActivityLevel.Light: return 1.375;
                case ActivityLevel.Moderate: return 1.55;
                case ActivityLevel.VeryActive: return 1.725;
                case ActivityLevel.ExtraActive: return 1.9;
            }

            guessed = true;
            int days = stats?.TrainingDaysPerWeek ?? 2;
            if (days <= 0) return 1.2;
            if (days <= 2) return 1.375;
            if (days <= 5) return 1.55;
            return 1.725;
        }

        public static double? Bmi(UserStats stats)
        {
            if (stats == null || !stats.HeightCm.HasValue || !stats.WeightKg.HasValue || stats.HeightCm.Value <= 0) return null;
            double m = stats.HeightCm.Value / 100.0;
            return Math.Round(stats.WeightKg.Value / (m * m), 1);
        }

        /// <summary>Daily calories to go from the goal's current weight to its target by its date.</summary>
        public static CalorieEstimateView CalorieEstimate(Goal goal, UserStats stats, DateTime today)
        {
            var view = new CalorieEstimateView();
            double? current = goal.CurrentValue ?? goal.StartValue;

            var missing = new List<string>();
            if (stats == null || !stats.HeightCm.HasValue) missing.Add("height");
            if (stats == null || !stats.BirthYear.HasValue) missing.Add("year of birth");
            if (missing.Count > 0 || !current.HasValue)
            {
                view.MissingText = "Add your " + string.Join(" and ", missing) + " in My Stats to see a daily calorie estimate.";
                return view;
            }

            bool guessed;
            double bmr = Bmr(stats, current.Value, today).Value;
            double maintenance = bmr * ActivityFactor(stats, out guessed);

            view.Available = true;
            view.ActivityGuessed = guessed;
            view.MaintenanceKcal = Round10(maintenance);

            if (!goal.TargetDate.HasValue)
            {
                view.Summary = "About " + view.MaintenanceKcal.ToString("N0", Inv) + " kcal a day keeps your weight steady. Add a target date to get a daily target.";
                return view;
            }

            int daysLeft = (int)(goal.TargetDate.Value.Date - today.Date).TotalDays;
            if (daysLeft <= 0)
            {
                view.Summary = "About " + view.MaintenanceKcal.ToString("N0", Inv) + " kcal a day keeps your weight steady. The target date has passed; pick a new one for a daily target.";
                return view;
            }

            double change = goal.TargetWeight - current.Value; // negative = lose
            double daily = change * KcalPerKg / daysLeft;
            double target = maintenance + daily;

            view.DailyChangeKcal = Round10(daily);
            view.TargetKcal = Round10(target);
            view.KgPerWeek = Math.Round(change / (daysLeft / 7.0), 2);

            string direction = daily < 0 ? "deficit" : "surplus";
            view.Summary = "Eat about " + view.TargetKcal.Value.ToString("N0", Inv) + " kcal a day (" +
                           Math.Abs(view.DailyChangeKcal.Value).ToString("N0", Inv) + " kcal " + direction +
                           " from ~" + view.MaintenanceKcal.ToString("N0", Inv) + " maintenance).";

            // One warning, most important first
            double weeklyPercent = Math.Abs(view.KgPerWeek.Value) / current.Value * 100;
            double floor = stats.Sex == Sex.Female ? 1200 : 1500;
            if (change < 0 && target < floor)
            {
                view.Warning = "That's below " + floor.ToString("N0", Inv) + " kcal a day, which is generally too low without medical supervision. Consider a later target date.";
            }
            else if (change < 0 && weeklyPercent > 1)
            {
                view.Warning = "That's about " + Math.Abs(view.KgPerWeek.Value).ToString("0.0", Inv) + " kg a week, faster than the ~1% of bodyweight a week that's usually sustainable. Consider a later date.";
            }
            else if (change > 0 && view.KgPerWeek.Value > 0.5)
            {
                view.Warning = "Gaining more than ~0.5 kg a week is mostly fat for most people. A later date gives a leaner gain.";
            }

            return view;
        }

        /// <summary>Distinct days trained (lifting sessions or cardio) Monday to Sunday of the week containing <paramref name="today"/>.</summary>
        public static int TrainingDaysThisWeek(DataContext db, int userId, DateTime today)
        {
            var start = WeekStart(today);
            var end = start.AddDays(7);
            var days = db.Sessions.AsNoTracking()
                .Where(s => s.UserId == userId && ((s.Date != null && s.Date >= start && s.Date < end) || (s.Date == null && s.DateAdded >= start && s.DateAdded < end)))
                .Select(s => s.Date ?? s.DateAdded)
                .ToList()
                .Where(d => d.HasValue)
                .Select(d => d.Value.Date)
                .ToList();

            // Cardio starts are stored in UTC; a day either side covers any time zone, then it's filtered exactly
            var fromUtc = start.AddDays(-1);
            var toUtc = end.AddDays(1);
            days.AddRange(db.CardioActivities.AsNoTracking()
                .Where(c => c.UserId == userId && c.StartTime >= fromUtc && c.StartTime < toUtc)
                .Select(c => c.StartTime)
                .ToList()
                .Select(t => DateTime.SpecifyKind(t, DateTimeKind.Utc).ToLocalTime().Date)
                .Where(d => d >= start && d < end));

            return days.Distinct().Count();
        }

        /// <summary>Text for the login congratulation, or null when the plan isn't reached (or there is no plan).</summary>
        public static string WeeklyCongrats(int? plannedDays, int trainedDays)
        {
            if (!plannedDays.HasValue || plannedDays.Value <= 0 || trainedDays < plannedDays.Value) return null;

            string days = trainedDays == 1 ? "1 training day" : trainedDays + " training days";
            int extra = trainedDays - plannedDays.Value;
            if (extra == 0) return "You've hit your plan: " + days + " this week. Great work!";
            return days + " this week, " + (extra == 1 ? "one more" : extra + " more") + " than your plan of " + plannedDays.Value + ". Great work!";
        }

        /// <summary>Exercises whose most recent session used bodyweight.</summary>
        public static List<string> BodyweightExerciseNames(DataContext db, int userId)
        {
            var bwSessionIds = new HashSet<int>(db.Sets.AsNoTracking()
                .Where(s => s.Session.UserId == userId && s.BodyweightKg != null)
                .Select(s => s.SessionId)
                .Distinct()
                .ToList());
            if (bwSessionIds.Count == 0) return new List<string>();

            var latest = db.Sessions.AsNoTracking()
                .Where(s => s.UserId == userId)
                .Select(s => new { s.Id, s.ExerciseId, s.Date, s.DateAdded })
                .ToList()
                .GroupBy(s => s.ExerciseId)
                .Select(g => g.OrderByDescending(s => s.Date ?? s.DateAdded).ThenByDescending(s => s.Id).First())
                .Where(s => bwSessionIds.Contains(s.Id))
                .Select(s => s.ExerciseId)
                .ToList();

            return db.Exercises.AsNoTracking()
                .Where(e => e.UserId == userId && latest.Contains(e.Id))
                .Select(e => e.Name)
                .ToList();
        }

        public static MyStatsView BuildView(DataContext db, int userId, DateTime today)
        {
            var stats = db.UserStats.AsNoTracking().FirstOrDefault(s => s.UserId == userId);
            var view = new MyStatsView
            {
                HeightCm = stats?.HeightCm,
                WeightKg = stats?.WeightKg,
                WeightDateIso = stats?.WeightDate?.ToString("yyyy-MM-dd", Inv),
                BirthYear = stats?.BirthYear,
                Sex = stats?.Sex ?? Sex.NotSet,
                TrainingDaysPerWeek = stats?.TrainingDaysPerWeek,
                ActivityLevel = stats?.ActivityLevel ?? ActivityLevel.NotSet,
                RestingHeartRate = stats?.RestingHeartRate,
                MaxHeartRate = stats?.MaxHeartRate,
                Age = Age(stats, today),
                Bmi = Bmi(stats),
                TrainingDaysThisWeek = TrainingDaysThisWeek(db, userId, today),
            };

            if (stats != null && stats.WeightKg.HasValue)
            {
                var bmr = Bmr(stats, stats.WeightKg.Value, today);
                if (bmr.HasValue)
                {
                    bool guessed;
                    view.BmrKcal = Round10(bmr.Value);
                    view.MaintenanceKcal = Round10(bmr.Value * ActivityFactor(stats, out guessed));
                    view.ActivityGuessed = guessed;
                }
            }

            view.WeeklyCongrats = WeeklyCongrats(view.TrainingDaysPerWeek, view.TrainingDaysThisWeek);
            return view;
        }

        public static DateTime WeekStart(DateTime date)
        {
            int offset = ((int)date.DayOfWeek + 6) % 7; // Monday = 0
            return date.Date.AddDays(-offset);
        }

        private static int Round10(double kcal)
        {
            return (int)(Math.Round(kcal / 10.0, MidpointRounding.AwayFromZero) * 10);
        }
    }
}
