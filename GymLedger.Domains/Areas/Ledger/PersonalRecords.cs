using GymLedger.Data;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger
{
    /// <summary>
    /// Personal records and progression hints for one exercise.
    ///
    /// A PR uses the same rule as the PR badge in the friends feed: the session's best set, as an Epley
    /// estimated one rep max, beats every other session of the exercise. The heaviest weight ever logged
    /// counts too (a "weight PR"), so a heavy single that doesn't move the estimate still gets noticed.
    /// The first session of an exercise is never a PR: there is nothing to beat yet.
    ///
    /// The hint looks at the last session. Its working sets are the ones at the heaviest weight, and the
    /// first of them sets the rep target. Every working set reaching it means "add weight"; any falling short
    /// means "stay and get all the reps"; a single top set means "beat it". Weights are whole kg, so the step
    /// is 2 kg (1 kg under 20 kg). Bodyweight-only sets (pull-ups with no belt) add a rep instead.
    /// </summary>
    public static class PersonalRecords
    {
        public class SetLine
        {
            public int SetNumber;
            public int Weight;
            public int Reps;
            public int? BodyweightKg;
        }

        public class SessionLine
        {
            public int Id;
            public DateTime Day;
            public DateTime SortKey;
            public List<SetLine> Sets = new List<SetLine>();
        }

        public class Top
        {
            public double Estimate;
            public int Weight;
            public int Reps;
            public int? BodyweightKg;
        }

        private const double Margin = 0.001;

        /// <summary>The set with the highest estimated one rep max; sets with no weight or no reps don't count.</summary>
        public static Top BestSet(IEnumerable<SetLine> sets)
        {
            Top best = null;
            foreach (var set in sets ?? Enumerable.Empty<SetLine>())
            {
                if (set == null || set.Weight <= 0 || set.Reps <= 0) continue;
                double estimate = set.Weight * GoalProgress.EpleyFactor(set.Reps);
                if (best == null || estimate > best.Estimate)
                {
                    best = new Top { Estimate = estimate, Weight = set.Weight, Reps = set.Reps, BodyweightKg = set.BodyweightKg };
                }
            }
            return best;
        }

        /// <summary>
        /// Whether <paramref name="session"/> is a new personal record against every other session of the
        /// exercise (<paramref name="others"/>, earlier or later). Null when it isn't, or there's nothing to compare with.
        /// </summary>
        public static PersonalRecordView Check(string exerciseName, IEnumerable<SetLine> session, IEnumerable<IEnumerable<SetLine>> others)
        {
            var mine = BestSet(session);
            if (mine == null) return null;

            var otherSets = (others ?? Enumerable.Empty<IEnumerable<SetLine>>())
                .SelectMany(s => s ?? Enumerable.Empty<SetLine>())
                .Where(s => s != null && s.Weight > 0 && s.Reps > 0)
                .ToList();
            if (otherSets.Count == 0) return null;

            var before = BestSet(otherSets);
            int heaviestBefore = otherSets.Max(s => s.Weight);
            int heaviestNow = session.Where(s => s != null && s.Reps > 0).Select(s => s.Weight).DefaultIfEmpty(0).Max();

            bool estimatePr = mine.Estimate > before.Estimate + Margin;
            bool weightPr = heaviestNow > heaviestBefore;
            if (!estimatePr && !weightPr) return null;

            var name = string.IsNullOrWhiteSpace(exerciseName) ? "this lift" : exerciseName.Trim();
            string text;
            if (estimatePr)
            {
                text = "New PR on " + name + "! " + SetText(mine) + " · est. " + Kg(mine.Estimate) + " one rep max (+" + Kg(mine.Estimate - before.Estimate) + ")";
                if (weightPr && mine.Weight != heaviestNow) text += ", and your heaviest " + Load(heaviestNow, BodyweightOf(session, heaviestNow)) + " yet";
            }
            else
            {
                text = "Weight PR on " + name + "! " + Load(heaviestNow, BodyweightOf(session, heaviestNow)) + " is the heaviest you've lifted (was " + Load(heaviestBefore, BodyweightOf(otherSets, heaviestBefore)) + ")";
            }

            return new PersonalRecordView
            {
                ExerciseName = name,
                IsEstimatePr = estimatePr,
                IsWeightPr = weightPr,
                Estimate = Math.Round(mine.Estimate, 1),
                PreviousEstimate = Math.Round(before.Estimate, 1),
                Text = text,
            };
        }

        /// <summary>What to try next time, from the last session of the exercise. HasHint is false when there's nothing to go on.</summary>
        public static ProgressHintView Hint(SessionLine last)
        {
            var none = new ProgressHintView { HasHint = false };
            if (last == null) return none;

            var done = last.Sets.Where(s => s != null && s.Reps > 0 && s.Weight > 0).OrderBy(s => s.SetNumber).ToList();
            if (done.Count == 0) return none;

            int top = done.Max(s => s.Weight);
            var working = done.Where(s => s.Weight == top).ToList();
            int target = working[0].Reps;
            int? bodyweight = working.Select(s => s.BodyweightKg).FirstOrDefault(b => b.HasValue);
            int extra = bodyweight.HasValue ? Math.Max(0, top - bodyweight.Value) : 0;
            bool bodyweightOnly = bodyweight.HasValue && extra == 0;

            var view = new ProgressHintView
            {
                HasHint = true,
                LastDateIso = last.Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Sets = working.Count,
                UseBodyweight = bodyweight.HasValue,
                AddExtraWeight = bodyweight.HasValue && extra > 0,
            };
            string lastText = Load(top, bodyweight) + " × " + string.Join(", ", working.Select(s => s.Reps));
            bool allHit = working.All(s => s.Reps >= target);

            if (!allHit)
            {
                view.Kind = "repeat";
                view.Title = "Get every rep first";
                view.Text = "Last time: " + lastText + ". Stay at " + Load(top, bodyweight) + " and aim for " + target + " reps on every set.";
                view.Weight = bodyweight.HasValue ? extra : top;
                view.Reps = target;
            }
            else if (bodyweightOnly)
            {
                view.Kind = "reps";
                view.Title = "Try +1 rep";
                view.Text = "You hit every rep last time (" + Scheme(working.Count, target) + " at bodyweight). Try " + (target + 1) + " reps per set.";
                view.Weight = 0;
                view.Reps = target + 1;
            }
            else
            {
                int baseKg = bodyweight.HasValue ? extra : top;
                int step = Step(baseKg);
                int next = baseKg + step;
                view.Weight = next;
                view.Reps = target;
                view.Title = "Try +" + step + " kg";
                var nextLoad = bodyweight.HasValue ? "bodyweight + " + next + " kg" : next + " kg";

                if (working.Count == 1)
                {
                    view.Kind = "beat";
                    view.Text = "Last time your top set was " + Load(top, bodyweight) + " × " + target + ". Try " + nextLoad + " × " + target + ", or " + (target + 1) + " reps at the same weight.";
                }
                else
                {
                    view.Kind = "increase";
                    view.Text = "You hit every rep last time (" + Scheme(working.Count, target) + " at " + Load(top, bodyweight) + "). Try " + nextLoad + " for " + Scheme(working.Count, target) + ".";
                }
            }
            return view;
        }

        /// <summary>The weight step: 2 kg, or 1 kg for light weights (dumbbells, small extra weight).</summary>
        public static int Step(int kg)
        {
            return kg < 20 ? 1 : 2;
        }

        // ---------------------------------------------------------------------------------------------
        // Database
        // ---------------------------------------------------------------------------------------------

        /// <summary>Every session of one exercise with its sets, oldest first (same day: by when it was logged).</summary>
        public static List<SessionLine> LoadHistory(DataContext db, int userId, int exerciseId)
        {
            var sessions = db.Sessions.AsNoTracking()
                .Where(s => s.UserId == userId && s.ExerciseId == exerciseId)
                .Select(s => new { s.Id, s.Date, s.DateAdded })
                .ToList()
                .Select(s => new SessionLine
                {
                    Id = s.Id,
                    Day = (s.Date ?? s.DateAdded ?? DateTime.Now).Date,
                    SortKey = (s.Date ?? s.DateAdded ?? DateTime.Now).Date + (s.DateAdded.HasValue ? s.DateAdded.Value.TimeOfDay : TimeSpan.Zero),
                })
                .ToList();
            if (sessions.Count == 0) return sessions;

            var sets = db.Sets.AsNoTracking()
                .Where(s => s.Session.UserId == userId && s.Session.ExerciseId == exerciseId)
                .Select(s => new { s.SessionId, s.SetNumber, s.Weight, s.Reps, s.BodyweightKg })
                .ToList()
                .ToLookup(s => s.SessionId, s => new SetLine { SetNumber = s.SetNumber, Weight = s.Weight, Reps = s.Reps, BodyweightKg = s.BodyweightKg });

            foreach (var session in sessions) session.Sets = sets[session.Id].ToList();
            return sessions.OrderBy(s => s.SortKey).ThenBy(s => s.Id).ToList();
        }

        /// <summary>Whether the session just saved is a PR. Never throws: a failed check shouldn't fail the save.</summary>
        public static PersonalRecordView CheckSaved(DataContext db, int userId, int exerciseId, int sessionId, string exerciseName)
        {
            try
            {
                var history = LoadHistory(db, userId, exerciseId);
                var mine = history.FirstOrDefault(s => s.Id == sessionId);
                if (mine == null) return null;
                return Check(exerciseName, mine.Sets, history.Where(s => s.Id != sessionId).Select(s => (IEnumerable<SetLine>)s.Sets));
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The hint for the next session of the exercise, from the latest one logged.</summary>
        public static ProgressHintView HintFor(DataContext db, int userId, int exerciseId)
        {
            return Hint(LoadHistory(db, userId, exerciseId).LastOrDefault());
        }

        // ---------------------------------------------------------------------------------------------
        // Text
        // ---------------------------------------------------------------------------------------------

        private static int? BodyweightOf(IEnumerable<SetLine> sets, int weight)
        {
            return sets.Where(s => s != null && s.Weight == weight).Select(s => s.BodyweightKg).FirstOrDefault(b => b.HasValue);
        }

        private static string Load(int weight, int? bodyweight)
        {
            if (!bodyweight.HasValue) return weight + " kg";
            int extra = weight - bodyweight.Value;
            return extra > 0 ? "bodyweight + " + extra + " kg" : "bodyweight";
        }

        private static string SetText(Top top)
        {
            var load = Load(top.Weight, top.BodyweightKg);
            return top.Reps <= 1 ? load : load + " × " + top.Reps;
        }

        private static string Scheme(int sets, int reps)
        {
            return sets + " × " + reps;
        }

        private static string Kg(double value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture) + " kg";
        }
    }
}
