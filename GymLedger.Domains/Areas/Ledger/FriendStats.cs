using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.QueryHandlers;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger
{
    /// <summary>
    /// Works out the numbers friends compare: activity, strength, goals and fasting.
    /// Loads everyone's data in a handful of queries (not per person), and only fills in
    /// the parts each friend has chosen to share. You always see all of your own.
    /// </summary>
    public static class FriendStats
    {
        public static FriendSettings SettingsOrDefault(DataContext db, int userId)
        {
            return db.FriendSettings.AsNoTracking().FirstOrDefault(s => s.UserId == userId) ?? new FriendSettings { UserId = userId };
        }

        public static List<FriendStatsView> Build(DataContext db, int meId, List<User> people)
        {
            var ids = people.Select(p => p.Id).ToList();
            var nowUtc = DateTime.UtcNow;
            var today = DateTime.Now.Date;

            var settings = db.FriendSettings.AsNoTracking().Where(s => ids.Contains(s.UserId)).ToList().ToDictionary(s => s.UserId);

            var sessions = db.Sessions.AsNoTracking()
                .Where(s => ids.Contains(s.UserId))
                .Select(s => new { s.Id, s.UserId, s.ExerciseId, s.Date, s.DateAdded })
                .ToList();

            var sets = db.Sets.AsNoTracking()
                .Where(s => ids.Contains(s.Session.UserId))
                .Select(s => new { s.SessionId, s.Weight, s.Reps, s.BodyweightKg })
                .ToList()
                .ToLookup(s => s.SessionId);

            var exercises = db.Exercises.AsNoTracking().Where(e => ids.Contains(e.UserId)).ToList();
            var goals = db.Goals.AsNoTracking().Where(g => ids.Contains(g.UserId)).ToList();
            var fasts = db.Fasts.AsNoTracking().Where(f => ids.Contains(f.UserId)).ToList();
            var maxes = db.OneRepMaxes.AsNoTracking()
                .Where(m => ids.Contains(m.UserId) && m.IncludeInGoals)
                .Select(m => new { m.UserId, m.ExerciseId, m.Date, m.DateAdded, m.Weight })
                .ToList();
            var cardio = CardioStats.LoadRows(db, ids);
            var heights = db.UserStats.AsNoTracking().Where(s => ids.Contains(s.UserId))
                .Select(s => new { s.UserId, s.HeightCm }).ToList()
                .ToDictionary(s => s.UserId, s => s.HeightCm);

            var result = new List<FriendStatsView>();

            foreach (var person in people)
            {
                bool isMe = person.Id == meId;
                FriendSettings share;
                if (!settings.TryGetValue(person.Id, out share)) share = new FriendSettings { UserId = person.Id };

                // Same shape the goals code uses, so goal progress here matches the Goals page exactly
                var data = new GoalTrainingData();
                foreach (var s in sessions.Where(x => x.UserId == person.Id))
                {
                    data.Sessions.Add(new GoalTrainingData.SessionData
                    {
                        ExerciseId = s.ExerciseId,
                        Date = (s.Date ?? s.DateAdded ?? DateTime.Now).Date,
                        Sets = sets[s.Id].Select(x => new KeyValuePair<int, int>(x.Weight, x.Reps)).ToList()
                    });
                }
                data.Maxes = maxes.Where(m => m.UserId == person.Id)
                    .Select(m => new GoalTrainingData.MaxData { ExerciseId = m.ExerciseId, Date = (m.Date ?? m.DateAdded ?? DateTime.Now).Date, Weight = m.Weight })
                    .ToList();
                // Cardio goals only count cardio that's shared (and are left out when it isn't)
                bool cardioShared = isMe || share.ShareCardio;
                if (cardioShared) data.Cardio = cardio.Where(c => c.UserId == person.Id).ToList();
                double? height;
                if (heights.TryGetValue(person.Id, out height)) data.HeightCm = height;

                var myExercises = exercises.Where(e => e.UserId == person.Id).ToDictionary(e => e.Id);

                var view = new FriendStatsView
                {
                    Username = person.Username,
                    IsMe = isMe,
                    SharesActivity = isMe || share.ShareActivity,
                    SharesStrength = isMe || share.ShareStrength,
                    SharesGoals = isMe || share.ShareGoals,
                    SharesFasting = isMe || share.ShareFasting,
                    SharesCardio = isMe || share.ShareCardio,
                };

                if (view.SharesActivity) view.Activity = Activity(data, today);
                if (view.SharesStrength)
                {
                    // A bodyweight lift's estimate gives the bodyweight away, so those only count when it's shared
                    var liftData = data;
                    if (!isMe && !share.ShareBodyweight)
                    {
                        liftData = new GoalTrainingData();
                        foreach (var s in sessions.Where(x => x.UserId == person.Id && !sets[x.Id].Any(y => y.BodyweightKg.HasValue)))
                        {
                            liftData.Sessions.Add(new GoalTrainingData.SessionData
                            {
                                ExerciseId = s.ExerciseId,
                                Date = (s.Date ?? s.DateAdded ?? DateTime.Now).Date,
                                Sets = sets[s.Id].Select(x => new KeyValuePair<int, int>(x.Weight, x.Reps)).ToList()
                            });
                        }
                    }
                    view.Lifts = Lifts(liftData, myExercises);
                }
                if (view.SharesGoals) view.Goals = Goals(goals.Where(g => g.UserId == person.Id && (cardioShared || !GoalCardio.IsCardio(g.GoalType))), myExercises, data, today, isMe || share.ShareBodyweight);
                if (view.SharesFasting) view.Fasting = Fasting(fasts.Where(f => f.UserId == person.Id), nowUtc);
                if (view.SharesCardio) view.Cardio = Cardio(cardio.Where(c => c.UserId == person.Id).ToList(), nowUtc);

                result.Add(view);
            }

            return result;
        }

        private static FriendActivityView Activity(GoalTrainingData data, DateTime today)
        {
            var week = today.AddDays(-6);   // last 7 days, today included
            var month = today.AddDays(-29); // last 30 days
            var recent = data.Sessions.Where(s => s.Date >= month && s.Date <= today).ToList();

            var view = new FriendActivityView
            {
                SessionsThisWeek = data.Sessions.Count(s => s.Date >= week && s.Date <= today),
                Sessions30Days = recent.Count,
                Sets30Days = recent.Sum(s => s.Sets.Count),
                Volume30Days = recent.Sum(s => s.Sets.Sum(x => (double)x.Key * x.Value)),
                StreakWeeks = StreakWeeks(data.Sessions.Select(s => s.Date), today),
            };

            var last = data.Sessions.Where(s => s.Date <= today).OrderByDescending(s => s.Date).FirstOrDefault();
            view.LastSessionIso = last == null ? null : Iso(last.Date);
            return view;
        }

        /// <summary>Weeks in a row (Monday to Sunday) with at least one session. This week only counts once you've trained in it.</summary>
        private static int StreakWeeks(IEnumerable<DateTime> dates, DateTime today)
        {
            var weeks = new HashSet<DateTime>(dates.Where(d => d <= today).Select(WeekStart));
            var week = WeekStart(today);
            if (!weeks.Contains(week)) week = week.AddDays(-7); // the streak is still alive until this week is over

            int streak = 0;
            while (weeks.Contains(week))
            {
                streak++;
                week = week.AddDays(-7);
            }
            return streak;
        }

        private static DateTime WeekStart(DateTime date)
        {
            int offset = ((int)date.DayOfWeek + 6) % 7; // Monday = 0
            return date.Date.AddDays(-offset);
        }

        /// <summary>Best estimated one rep max per exercise, from logged sets only.</summary>
        private static List<FriendLiftView> Lifts(GoalTrainingData data, Dictionary<int, Exercise> exercises)
        {
            var lifts = new List<FriendLiftView>();

            foreach (var group in data.Sessions.GroupBy(s => s.ExerciseId))
            {
                Exercise exercise;
                if (!exercises.TryGetValue(group.Key, out exercise)) continue;

                FriendLiftView best = null;
                foreach (var session in group)
                {
                    foreach (var set in session.Sets.Where(x => x.Key > 0 && x.Value > 0))
                    {
                        double estimate = set.Key * GoalProgress.EpleyFactor(set.Value);
                        if (best == null || estimate > best.EstimatedMax)
                        {
                            best = new FriendLiftView
                            {
                                Exercise = exercise.Name,
                                EstimatedMax = Math.Round(estimate, 1),
                                BestSet = set.Value <= 1 ? set.Key + " kg" : set.Key + " kg × " + set.Value,
                                DateIso = Iso(session.Date),
                            };
                        }
                    }
                }
                if (best != null) lifts.Add(best);
            }

            return lifts.OrderByDescending(l => l.EstimatedMax).ToList();
        }

        private static FriendGoalsView Goals(IEnumerable<Goal> goals, Dictionary<int, Exercise> exercises, GoalTrainingData data, DateTime today, bool includeBodyweight)
        {
            var view = new FriendGoalsView();
            var since = Iso(today.AddDays(-29));

            foreach (var goal in goals)
            {
                if (goal.GoalType == GoalType.Bodyweight && !includeBodyweight) continue;

                Exercise exercise = null;
                if (goal.ExerciseId.HasValue) exercises.TryGetValue(goal.ExerciseId.Value, out exercise);
                var built = GoalProgress.Build(goal, exercise, data, today);

                if (built.IsAchieved)
                {
                    view.Achieved++;
                    if (string.CompareOrdinal(built.AchievedDateIso, since) >= 0) view.AchievedLast30Days++;
                }
                else
                {
                    view.Active.Add(new FriendGoalView { Title = built.Title, Progress = built.Progress, Status = built.Status, StatusText = built.StatusText });
                }
            }

            view.Active = view.Active.OrderByDescending(g => g.Progress).ToList();
            return view;
        }

        private static FriendFastingView Fasting(IEnumerable<Fast> fasts, DateTime nowUtc)
        {
            var view = new FriendFastingView();
            var since = nowUtc.AddDays(-30);

            foreach (var fast in fasts)
            {
                if (!fast.EndTime.HasValue)
                {
                    view.Running.Add(FastMapper.ToView(fast));
                    continue;
                }

                if (fast.EndTime.Value < since) continue;
                double hours = (fast.EndTime.Value - fast.StartTime).TotalHours;
                view.Hours30Days += hours;
                if (hours > view.LongestHours30Days) view.LongestHours30Days = hours;
                if (hours >= fast.TargetHours) view.Completed30Days++;
            }

            view.Hours30Days = Math.Round(view.Hours30Days, 1);
            view.LongestHours30Days = Math.Round(view.LongestHours30Days, 1);
            view.Running = view.Running.OrderBy(f => f.StartUtc).ToList();
            return view;
        }

        /// <summary>Last 30 days of cardio, plus the best 5K ever. No routes.</summary>
        private static FriendCardioView Cardio(List<CardioStats.Row> rows, DateTime nowUtc)
        {
            var since = nowUtc.AddDays(-30);
            var recent = rows.Where(r => r.StartUtc >= since).ToList();
            var view = new FriendCardioView
            {
                Activities30Days = recent.Count,
                DistanceKm30Days = Math.Round(recent.Sum(r => r.Km ?? 0), 1),
                Seconds30Days = recent.Sum(r => r.Duration),
                LongestRunKm30Days = Math.Round(recent.Where(r => r.Type == CardioType.Run).Select(r => r.Km ?? 0).DefaultIfEmpty(0).Max(), 2),
            };

            foreach (var run in rows.Where(r => r.Type == CardioType.Run))
            {
                CardioStats.Effort effort;
                if (CardioStats.Efforts(run).TryGetValue(5000, out effort) && (!view.Best5kSeconds.HasValue || effort.Seconds < view.Best5kSeconds.Value))
                {
                    view.Best5kSeconds = effort.Seconds;
                }
            }
            return view;
        }

        private static string Iso(DateTime date)
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
    }
}
