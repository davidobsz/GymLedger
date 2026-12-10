using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger
{
    /// <summary>
    /// Cardio goals, worked out from the cardio log. Two kinds:
    ///  - Habits (CardioSessions, CardioDistance, Steps) repeat: this week's count or km against the
    ///    target (weeks run Monday to Sunday, in the server's time zone), or the average daily steps
    ///    over the last 7 days. They're never "achieved" for good; instead they show a streak.
    ///  - CardioTime is a one-off like a lift goal: achieved by the first effort at or under the time
    ///    over the distance (a GPS split, or a logged activity within 1% of the distance).
    /// </summary>
    public static class GoalCardio
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-GB");

        public static bool IsCardio(GoalType type)
        {
            return type == GoalType.CardioSessions || type == GoalType.CardioDistance || type == GoalType.Steps || type == GoalType.CardioTime;
        }

        public static bool IsHabit(GoalType type)
        {
            return type == GoalType.CardioSessions || type == GoalType.CardioDistance || type == GoalType.Steps;
        }

        /// <summary>Types a time goal can be set for: the ones with best-time distances.</summary>
        public static bool HasTimeGoals(CardioType type)
        {
            return CardioStats.DistancesFor(type).Length > 0;
        }

        public static string Label(CardioType? type)
        {
            if (!type.HasValue) return "Cardio";
            switch (type.Value)
            {
                case CardioType.Cycle: return "Ride";
                case CardioType.Other: return "Other cardio";
                default: return type.Value.ToString();
            }
        }

        public static string Icon(GoalType goalType, CardioType? type)
        {
            if (goalType == GoalType.Steps) return "fa-shoe-prints";
            if (!type.HasValue) return "fa-heart-pulse";
            switch (type.Value)
            {
                case CardioType.Run: return "fa-person-running";
                case CardioType.Walk: return "fa-person-walking";
                case CardioType.Cycle: return "fa-person-biking";
                case CardioType.Swim: return "fa-person-swimming";
                case CardioType.Row: return "fa-water";
                case CardioType.Hike: return "fa-person-hiking";
                case CardioType.Elliptical: return "fa-stairs";
                default: return "fa-heart-pulse";
            }
        }

        public static CardioStats.Distance DistanceFor(CardioType type, int? meters)
        {
            return meters.HasValue ? CardioStats.DistancesFor(type).FirstOrDefault(d => d.Key == meters.Value) : null;
        }

        public static string Title(Goal goal)
        {
            double t = goal.TargetWeight;
            switch (goal.GoalType)
            {
                case GoalType.CardioSessions:
                    int n = (int)Math.Round(t);
                    return Label(goal.CardioType) + " " + (n == 1 ? "once" : n == 2 ? "twice" : n + " times") + " a week";
                case GoalType.CardioDistance:
                    return goal.CardioType.HasValue
                        ? Label(goal.CardioType) + " " + Number(t) + " km a week"
                        : Number(t) + " km of cardio a week";
                case GoalType.Steps:
                    return ((int)Math.Round(t)).ToString("N0", Inv) + " steps a day";
                default:
                    var type = goal.CardioType ?? CardioType.Run;
                    var d = DistanceFor(type, goal.TargetMeters);
                    string distance = d == null ? "?" : d.Label;
                    return (type == CardioType.Run ? "" : Label(type) + " ") + distance + " in " + CardioStats.Clock(t);
            }
        }

        public static string TargetText(Goal goal)
        {
            double t = goal.TargetWeight;
            switch (goal.GoalType)
            {
                case GoalType.CardioSessions: return (int)Math.Round(t) + " a week";
                case GoalType.CardioDistance: return Number(t) + " km a week";
                case GoalType.Steps: return ((int)Math.Round(t)).ToString("N0", Inv) + " a day";
                default: return CardioStats.Clock(t);
            }
        }

        public static GoalView Build(Goal goal, GoalTrainingData data, DateTime today, GoalView view)
        {
            today = today.Date;
            view.Icon = Icon(goal.GoalType, goal.CardioType);
            view.CardioType = goal.CardioType.HasValue ? goal.CardioType.Value.ToString() : null;
            view.TargetMeters = goal.TargetMeters;
            view.TargetText = TargetText(goal);
            view.StartValue = null;

            var rows = (data.Cardio ?? new List<CardioStats.Row>())
                .Where(r => !goal.CardioType.HasValue || r.Type == goal.CardioType.Value || goal.GoalType == GoalType.Steps)
                .ToList();

            if (goal.GoalType == GoalType.CardioTime) return BuildTime(goal, rows, today, view);

            // Habits have no end date: the target is every week (or every day for steps)
            view.TargetDateIso = null;
            view.DaysLeft = null;

            if (goal.GoalType == GoalType.Steps) return BuildSteps(goal, rows, data.HeightCm, today, view);

            bool sessions = goal.GoalType == GoalType.CardioSessions;
            double target = goal.TargetWeight;
            var weekStart = WeekStart(today);
            Func<DateTime, double> week = ws => rows
                .Where(r => Day(r) >= ws && Day(r) < ws.AddDays(7))
                .Sum(r => sessions ? 1 : (r.Km ?? 0));

            double current = Math.Round(week(weekStart), 2);
            double last = Math.Round(week(weekStart.AddDays(-7)), 2);
            bool done = current >= target - 0.001;

            // Weeks in a row the target was hit, counting this week once it's done
            int streak = 0;
            var ws2 = done ? weekStart : weekStart.AddDays(-7);
            for (int i = 0; i < 520 && week(ws2) >= target - 0.001; i++, ws2 = ws2.AddDays(-7)) streak++;

            int daysLeft = 7 - (today - weekStart).Days;
            view.CurrentValue = current;
            view.Progress = (int)Math.Max(0, Math.Min(100, Math.Floor(current / target * 100)));
            view.CurrentText = sessions
                ? Number(current) + " of " + Number(target) + " this week"
                : Number(current) + " of " + Number(target) + " km this week";
            view.StartText = "Last week: " + (sessions ? Number(last) : Number(last) + " km");

            if (done)
            {
                view.Status = "on-pace";
                view.StatusText = "Done this week" + (streak > 1 ? " · " + streak + " week streak" : "");
            }
            else
            {
                double left = target - current;
                string leftText = sessions ? Number(Math.Ceiling(left)) + " more" : Number(Math.Round(left, 1)) + " km more";
                view.Status = daysLeft <= 1 ? "behind" : "early";
                view.StatusText = leftText + " · " + (daysLeft == 1 ? "last day" : daysLeft + " days left") + " this week" +
                    (streak > 0 ? " · " + streak + " week streak" : "");
            }
            return view;
        }

        private static GoalView BuildSteps(Goal goal, List<CardioStats.Row> rows, double? heightCm, DateTime today, GoalView view)
        {
            var from = today.AddDays(-6);
            long total = 0;
            bool anyEstimate = false;
            foreach (var r in rows.Where(x => Day(x) >= from && Day(x) <= today))
            {
                bool estimate;
                var steps = CardioStats.Steps(r, heightCm, out estimate);
                if (!steps.HasValue) continue;
                total += steps.Value;
                anyEstimate |= estimate;
            }

            double average = Math.Round(total / 7.0);
            double target = goal.TargetWeight;
            view.CurrentValue = average;
            view.Progress = (int)Math.Max(0, Math.Min(100, Math.Floor(average / target * 100)));
            view.CurrentText = average.ToString("N0", Inv) + " a day";
            view.StartText = anyEstimate ? "Last 7 days, some steps estimated" : "Average over the last 7 days";

            if (average >= target)
            {
                view.Status = "on-pace";
                view.StatusText = "On target over the last 7 days";
            }
            else if (total == 0)
            {
                view.Status = "no-data";
                view.StatusText = "No walks, hikes or runs in the last 7 days";
            }
            else
            {
                view.Status = "behind";
                view.StatusText = (target - average).ToString("N0", Inv) + " a day below target";
            }
            return view;
        }

        private static GoalView BuildTime(Goal goal, List<CardioStats.Row> rows, DateTime today, GoalView view)
        {
            var startDate = (goal.DateAdded ?? today).Date;
            double target = goal.TargetWeight;
            int key = goal.TargetMeters ?? 0;
            var type = goal.CardioType ?? CardioType.Run;
            var d = DistanceFor(type, goal.TargetMeters);

            var efforts = new List<KeyValuePair<DateTime, CardioStats.Effort>>();
            foreach (var r in rows.Where(x => x.Type == type))
            {
                CardioStats.Effort e;
                if (CardioStats.Efforts(r).TryGetValue(key, out e)) efforts.Add(new KeyValuePair<DateTime, CardioStats.Effort>(Day(r), e));
            }

            // Achieved only by a real time over the distance, not a scaled one
            var hit = efforts.Where(e => !e.Value.IsEstimate && e.Value.Seconds <= target + 0.05).OrderBy(e => e.Key).FirstOrDefault();
            DateTime? achievedDate = hit.Value != null ? hit.Key : (DateTime?)null;

            var best = efforts.OrderBy(e => e.Value.Seconds).FirstOrDefault();
            double? current = best.Value != null ? Math.Round(best.Value.Seconds, 1) : (double?)null;
            var before = efforts.Where(e => e.Key < startDate).OrderBy(e => e.Value.Seconds).FirstOrDefault();

            view.CurrentValue = current;
            view.CurrentText = current.HasValue ? CardioStats.Clock(current.Value) + (best.Value.IsEstimate ? " (scaled)" : "") : null;
            if (before.Value != null)
            {
                view.StartValue = Math.Round(before.Value.Seconds, 1);
                view.StartText = "Started at " + CardioStats.Clock(before.Value.Seconds);
            }

            view.IsAchieved = achievedDate.HasValue;
            view.AchievedDateIso = achievedDate.HasValue ? achievedDate.Value.ToString("yyyy-MM-dd", Inv) : null;
            view.DaysLeft = goal.TargetDate.HasValue ? (int?)(goal.TargetDate.Value.Date - today).TotalDays : null;

            if (view.IsAchieved)
            {
                view.Progress = 100;
                view.Status = "achieved";
                view.StatusText = "Achieved " + achievedDate.Value.ToString("d MMM yyyy", En);
                return view;
            }

            view.Progress = current.HasValue ? (int)Math.Max(0, Math.Min(99, Math.Floor(target / current.Value * 100))) : 0;

            if (view.DaysLeft.HasValue && view.DaysLeft.Value < 0)
            {
                int ago = -view.DaysLeft.Value;
                view.Status = "overdue";
                view.StatusText = "Target date passed " + ago + (ago == 1 ? " day ago" : " days ago");
                return view;
            }
            if (!current.HasValue)
            {
                view.Status = "no-data";
                view.StatusText = "No " + (d == null ? "" : d.Label + " ") + "times yet";
                return view;
            }
            if (!goal.TargetDate.HasValue)
            {
                view.Status = "no-deadline";
                view.StatusText = "No target date";
                return view;
            }

            double remaining = current.Value - target;
            double weeksLeft = Math.Max(1, view.DaysLeft.Value) / 7.0;
            view.NeededText = "Needs ~" + Math.Ceiling(remaining / weeksLeft).ToString("0", Inv) + " s faster a week";

            // Pace: how fast you've been getting quicker since you set it
            DateTime baselineDate = startDate;
            double? baseline = view.StartValue;
            if (!baseline.HasValue)
            {
                var first = efforts.Where(e => e.Key >= startDate).OrderBy(e => e.Key).FirstOrDefault();
                if (first.Value != null) { baseline = first.Value.Seconds; baselineDate = first.Key; }
            }
            int elapsed = (today - baselineDate).Days;
            double gained = baseline.HasValue ? baseline.Value - current.Value : 0;

            if (elapsed >= 7 && gained > 0)
            {
                bool onPace = gained / elapsed * Math.Max(0, view.DaysLeft.Value) >= remaining;
                view.Status = onPace ? "on-pace" : "behind";
                view.StatusText = onPace ? "On pace" : "Behind pace";
            }
            else if (elapsed >= 14)
            {
                view.Status = "no-progress";
                view.StatusText = "No progress since you set it";
            }
            else
            {
                view.Status = "early";
                view.StatusText = "Too early to judge pace";
            }
            return view;
        }

        /// <summary>The best time so far over the goal's distance (real or scaled), to refuse a goal that's already done.</summary>
        public static double? BestRealSeconds(List<CardioStats.Row> rows, CardioType type, int meters)
        {
            double? best = null;
            foreach (var r in rows.Where(x => x.Type == type))
            {
                CardioStats.Effort e;
                if (CardioStats.Efforts(r).TryGetValue(meters, out e) && !e.IsEstimate && (!best.HasValue || e.Seconds < best.Value)) best = e.Seconds;
            }
            return best;
        }

        /// <summary>The local day an activity happened on.</summary>
        internal static DateTime Day(CardioStats.Row row)
        {
            return row.StartUtc.ToLocalTime().Date;
        }

        internal static DateTime WeekStart(DateTime day)
        {
            return day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        }

        private static string Number(double value)
        {
            return value.ToString("0.##", Inv);
        }
    }
}
