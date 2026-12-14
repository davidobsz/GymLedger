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
    /// Works out how far along a goal is from the sessions you have logged.
    ///
    /// A lift goal is "TargetSets sets of at least TargetReps reps at TargetWeight, in one session".
    /// It is achieved only when a session really did that (QualifyingLifts). Progress and pace use
    /// Scores, which turn every set into an Epley estimate so near misses count (100 kg x 6 is about
    /// 97 kg at 7 reps). Only sessions count, plus any one rep max you ticked "Include in Goals" on
    /// (a max is a single, so it scores as 1 x its weight).
    /// </summary>
    public class GoalTrainingData
    {
        internal class SessionData
        {
            public int ExerciseId;
            public DateTime Date;
            public List<KeyValuePair<int, int>> Sets; // weight, reps
        }

        internal class MaxData
        {
            public int ExerciseId;
            public DateTime Date;
            public double Weight;
        }

        internal List<SessionData> Sessions = new List<SessionData>();
        internal List<MaxData> Maxes = new List<MaxData>();

        /// <summary>Cardio activities, oldest first, for cardio goals. Empty when they aren't shared.</summary>
        internal List<CardioStats.Row> Cardio = new List<CardioStats.Row>();

        /// <summary>From My Stats, for estimating steps when they weren't typed in.</summary>
        internal double? HeightCm;

        /// <summary>Loads every session, set, one rep max and cardio activity of the user.</summary>
        public static GoalTrainingData Load(DataContext db, int userId)
        {
            var data = new GoalTrainingData();

            var sessions = db.Sessions.AsNoTracking()
                .Where(s => s.UserId == userId)
                .Select(s => new { s.Id, s.ExerciseId, s.Date, s.DateAdded })
                .ToList();

            var sets = db.Sets.AsNoTracking()
                .Where(s => s.Session.UserId == userId)
                .Select(s => new { s.SessionId, s.Weight, s.Reps })
                .ToList()
                .ToLookup(s => s.SessionId);

            foreach (var s in sessions)
            {
                data.Sessions.Add(new SessionData
                {
                    ExerciseId = s.ExerciseId,
                    Date = (s.Date ?? s.DateAdded ?? DateTime.Now).Date,
                    Sets = sets[s.Id].Select(x => new KeyValuePair<int, int>(x.Weight, x.Reps)).ToList()
                });
            }

            data.Maxes = db.OneRepMaxes.AsNoTracking()
                .Where(m => m.UserId == userId && m.IncludeInGoals)
                .Select(m => new { m.ExerciseId, m.Date, m.DateAdded, m.Weight })
                .ToList()
                .Select(m => new MaxData { ExerciseId = m.ExerciseId, Date = (m.Date ?? m.DateAdded ?? DateTime.Now).Date, Weight = m.Weight })
                .ToList();

            data.Cardio = CardioStats.LoadRows(db, new List<int> { userId });
            data.HeightCm = db.UserStats.AsNoTracking().Where(s => s.UserId == userId).Select(s => s.HeightCm).FirstOrDefault();

            return data;
        }

        /// <summary>One entry per session (and recorded max) that counts towards the goal: its date and qualifying weight.</summary>
        public List<KeyValuePair<DateTime, double>> QualifyingLifts(int exerciseId, int targetSets, int targetReps)
        {
            var result = new List<KeyValuePair<DateTime, double>>();
            targetSets = Math.Max(1, targetSets);
            targetReps = Math.Max(1, targetReps);

            foreach (var session in Sessions.Where(s => s.ExerciseId == exerciseId))
            {
                var weights = session.Sets
                    .Where(s => s.Value >= targetReps)
                    .Select(s => s.Key)
                    .OrderByDescending(w => w)
                    .ToList();

                if (weights.Count >= targetSets)
                {
                    result.Add(new KeyValuePair<DateTime, double>(session.Date, weights[targetSets - 1]));
                }
            }

            if (targetSets == 1 && targetReps == 1)
            {
                result.AddRange(Maxes.Where(m => m.ExerciseId == exerciseId).Select(m => new KeyValuePair<DateTime, double>(m.Date, m.Weight)));
            }

            return result.OrderBy(r => r.Key).ToList();
        }

        /// <summary>
        /// Every session's strength for the goal, so near misses count too (100 kg x 6 towards 100 kg x 7).
        /// Each set becomes an estimated one rep max (Epley); the session's score is the TargetSets-th best of
        /// those, converted back to "kg at the target reps". Score = TargetWeight means the goal is reached.
        /// </summary>
        public List<GoalScore> Scores(int exerciseId, int targetSets, int targetReps)
        {
            var result = new List<GoalScore>();
            targetSets = Math.Max(1, targetSets);
            double targetFactor = GoalProgress.EpleyFactor(targetReps);

            foreach (var session in Sessions.Where(s => s.ExerciseId == exerciseId))
            {
                var ranked = session.Sets
                    .Where(s => s.Key > 0 && s.Value > 0)
                    .Select(s => new { Weight = (double)s.Key, Reps = s.Value, Strength = s.Key * GoalProgress.EpleyFactor(s.Value) })
                    .OrderByDescending(s => s.Strength)
                    .ToList();

                if (ranked.Count >= targetSets)
                {
                    var set = ranked[targetSets - 1];
                    result.Add(new GoalScore { Date = session.Date, Weight = set.Weight, Reps = set.Reps, Value = set.Strength / targetFactor });
                }
            }

            if (targetSets == 1)
            {
                result.AddRange(Maxes.Where(m => m.ExerciseId == exerciseId)
                    .Select(m => new GoalScore { Date = m.Date, Weight = m.Weight, Reps = 1, Value = m.Weight / targetFactor }));
            }

            return result.OrderBy(r => r.Date).ToList();
        }
    }

    public class GoalScore
    {
        public DateTime Date;
        public double Weight;
        public int Reps;

        /// <summary>Equivalent kg at the goal's target reps.</summary>
        public double Value;
    }

    public static class GoalProgress
    {
        private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-GB");

        public static bool BodyweightReached(Goal goal, double current)
        {
            bool losing = goal.StartValue.HasValue && goal.TargetWeight < goal.StartValue.Value;
            return losing ? current <= goal.TargetWeight : current >= goal.TargetWeight;
        }

        public static string Title(Goal goal, string exerciseName)
        {
            if (GoalCardio.IsCardio(goal.GoalType)) return GoalCardio.Title(goal);

            if (goal.GoalType == GoalType.Bodyweight)
            {
                return $"Reach {Kg(goal.TargetWeight)} bodyweight";
            }

            var name = string.IsNullOrEmpty(exerciseName) ? "Deleted exercise" : exerciseName;
            if (goal.TargetSets <= 1 && goal.TargetReps <= 1) return $"{name} {Kg(goal.TargetWeight)}";
            if (goal.TargetSets <= 1) return $"{name} {Kg(goal.TargetWeight)} × {goal.TargetReps}";
            return $"{name} {goal.TargetSets}×{goal.TargetReps} at {Kg(goal.TargetWeight)}";
        }

        public static GoalView Build(Goal goal, Exercise exercise, GoalTrainingData data, DateTime today)
        {
            today = today.Date;
            var startDate = (goal.DateAdded ?? today).Date;

            var view = new GoalView
            {
                UniqueId = goal.UniqueId,
                GoalType = goal.GoalType,
                Title = Title(goal, exercise?.Name),
                ExerciseName = exercise?.Name,
                ExerciseUniqueId = exercise?.UniqueId,
                TargetSets = goal.TargetSets,
                TargetReps = goal.TargetReps,
                TargetWeight = goal.TargetWeight,
                StartValue = goal.StartValue,
                StartDateIso = Iso(startDate),
                TargetDateIso = Iso(goal.TargetDate),
                Icon = goal.GoalType == GoalType.Bodyweight ? "fa-weight-scale" : "fa-dumbbell",
            };

            if (GoalCardio.IsCardio(goal.GoalType)) return GoalCardio.Build(goal, data, today, view);

            double? current;
            DateTime? achievedDate;
            double? baseline = goal.StartValue;
            DateTime baselineDate = startDate;
            int direction = 1; // +1 the value has to go up, -1 it has to come down (losing weight)

            if (goal.GoalType == GoalType.Bodyweight)
            {
                current = goal.CurrentValue ?? goal.StartValue;
                achievedDate = goal.AchievedDate;
                view.CurrentValueDateIso = Iso(goal.CurrentValueDate);
                if (goal.StartValue.HasValue && goal.TargetWeight < goal.StartValue.Value) direction = -1;
            }
            else
            {
                // Achieved only when a session really did the sets x reps at the weight
                var lifts = exercise == null
                    ? new List<KeyValuePair<DateTime, double>>()
                    : data.QualifyingLifts(exercise.Id, goal.TargetSets, goal.TargetReps);
                var hits = lifts.Where(l => l.Value >= goal.TargetWeight).ToList();
                achievedDate = hits.Count > 0 ? hits[0].Key : (DateTime?)null;

                // Progress and pace use every session, so 100 kg x 6 counts towards 100 kg x 7
                var scores = exercise == null
                    ? new List<GoalScore>()
                    : data.Scores(exercise.Id, goal.TargetSets, goal.TargetReps);

                var best = scores.OrderByDescending(s => s.Value).FirstOrDefault();
                current = best == null ? (double?)null : Math.Round(Math.Min(best.Value, achievedDate.HasValue ? double.MaxValue : goal.TargetWeight - 0.01), 1);
                view.CurrentText = best == null ? null : SetText(best);

                // Where you were when you set the goal: your best before that day
                var before = scores.Where(s => s.Date < startDate).OrderByDescending(s => s.Value).FirstOrDefault();
                if (before != null)
                {
                    baseline = Math.Min(before.Value, current ?? before.Value);
                    view.StartValue = Math.Round(baseline.Value, 1);
                    view.StartText = SetText(before);
                }
                else
                {
                    // No history when the goal was set: measure pace from the first session after it
                    baseline = null;
                    view.StartValue = null;
                    var first = scores.FirstOrDefault(s => s.Date >= startDate);
                    if (first != null)
                    {
                        baseline = first.Value;
                        baselineDate = first.Date;
                    }
                }
            }

            view.CurrentValue = current;
            view.IsAchieved = achievedDate.HasValue;
            view.AchievedDateIso = Iso(achievedDate);
            view.DaysLeft = goal.TargetDate.HasValue ? (int?)(goal.TargetDate.Value.Date - today).TotalDays : null;

            // Progress bar: lifts show how close your best is to the target (90 of 100 kg is 90%),
            // bodyweight shows how much of the change from your starting weight is done
            if (view.IsAchieved)
            {
                view.Progress = 100;
            }
            else if (current.HasValue)
            {
                double from = goal.GoalType == GoalType.Bodyweight ? (goal.StartValue ?? current.Value) : 0;
                double span = goal.TargetWeight - from;
                double done = span == 0 ? 1 : (current.Value - from) / span;
                view.Progress = (int)Math.Max(0, Math.Min(99, Math.Floor(done * 100)));
            }

            // Status and pace
            if (view.IsAchieved)
            {
                view.Status = "achieved";
                view.StatusText = "Achieved " + achievedDate.Value.ToString("d MMM yyyy", En);
                return view;
            }

            if (view.DaysLeft.HasValue && view.DaysLeft.Value < 0)
            {
                view.Status = "overdue";
                int ago = -view.DaysLeft.Value;
                view.StatusText = "Target date passed " + ago + (ago == 1 ? " day ago" : " days ago");
                return view;
            }

            if (!current.HasValue)
            {
                view.Status = "no-data";
                view.StatusText = "No sessions count towards this yet";
                return view;
            }

            if (!goal.TargetDate.HasValue)
            {
                view.Status = "no-deadline";
                view.StatusText = "No target date";
                return view;
            }

            double remaining = Math.Abs(goal.TargetWeight - current.Value);
            double weeksLeft = Math.Max(1, view.DaysLeft.Value) / 7.0;
            view.NeededPerWeek = Math.Round(remaining / weeksLeft, 2);

            int elapsed = (today - baselineDate).Days;
            double gained = baseline.HasValue ? (current.Value - baseline.Value) * direction : 0;

            if (elapsed >= 7 && gained > 0)
            {
                double perDay = gained / elapsed;
                bool onPace = perDay * Math.Max(0, view.DaysLeft.Value) >= remaining;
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

        /// <summary>Epley: estimated one rep max = weight x (1 + reps / 30). A single is taken as it is.</summary>
        public static double EpleyFactor(int reps)
        {
            return reps <= 1 ? 1.0 : 1.0 + reps / 30.0;
        }

        private static string SetText(GoalScore score)
        {
            return score.Reps <= 1 ? Kg(score.Weight) : $"{Kg(score.Weight)} × {score.Reps}";
        }

        private static string Kg(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture) + " kg";
        }

        private static string Iso(DateTime? date)
        {
            return date.HasValue ? date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
        }
    }
}
