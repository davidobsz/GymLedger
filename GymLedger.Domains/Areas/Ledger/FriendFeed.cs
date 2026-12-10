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
    /// The friends activity feed: sessions (with PRs marked), goals achieved and fasts finished in the
    /// last 30 days, for you and your accepted friends. Everything follows each friend's sharing switches,
    /// checked here on the server:
    ///   sessions  need Activity             (the PR badge on them also needs Strength)
    ///   PRs       need Strength             (shown on their own when Activity is off)
    ///   goals     need Goals                (bodyweight goals also need "Bodyweight goals too")
    ///   fasts     need Fasting
    /// Kudos go on sessions. Counts are shown to everyone who can see the session; the names of who
    /// reacted only to the session's owner.
    /// </summary>
    public static class FriendFeed
    {
        public const int Days = 30;
        public const int MaxItems = 80;

        private class SessionRow
        {
            public int Id;
            public string UniqueId;
            public int UserId;
            public int ExerciseId;
            public DateTime Day;
            public DateTime SortKey;
        }

        private class Best
        {
            public double Estimate;
            public int Weight;
            public int Reps;
            public int Sets;
        }

        public static FriendFeedView Build(DataContext db, User me)
        {
            var friendIds = AcceptedFriendIds(db, me.Id);
            var ids = new List<int> { me.Id };
            ids.AddRange(friendIds);

            var names = db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.Username }).ToList().ToDictionary(u => u.Id, u => u.Username);
            var settings = db.FriendSettings.AsNoTracking().Where(s => ids.Contains(s.UserId)).ToList().ToDictionary(s => s.UserId);

            var today = DateTime.Now.Date;
            var since = today.AddDays(-(Days - 1));
            var sinceIso = Iso(since);
            var nowUtc = DateTime.UtcNow;

            // Whole history: a PR is "better than every earlier session of that exercise"
            var sessions = db.Sessions.AsNoTracking()
                .Where(s => ids.Contains(s.UserId))
                .Select(s => new { s.Id, s.UniqueId, s.UserId, s.ExerciseId, s.Date, s.DateAdded })
                .ToList()
                .Select(s => new SessionRow
                {
                    Id = s.Id,
                    UniqueId = s.UniqueId,
                    UserId = s.UserId,
                    ExerciseId = s.ExerciseId,
                    Day = (s.Date ?? s.DateAdded ?? DateTime.Now).Date,
                    // Sessions only have a day; order ones on the same day by when they were logged
                    SortKey = (s.Date ?? s.DateAdded ?? DateTime.Now).Date + (s.DateAdded.HasValue ? s.DateAdded.Value.TimeOfDay : TimeSpan.Zero),
                })
                .ToList();

            var sets = db.Sets.AsNoTracking()
                .Where(s => ids.Contains(s.Session.UserId))
                .Select(s => new { s.SessionId, s.Weight, s.Reps })
                .ToList()
                .ToLookup(s => s.SessionId, s => new KeyValuePair<int, int>(s.Weight, s.Reps));

            var exercises = db.Exercises.AsNoTracking().Where(e => ids.Contains(e.UserId)).ToList().ToDictionary(e => e.Id);
            var goals = db.Goals.AsNoTracking().Where(g => ids.Contains(g.UserId)).ToList();
            var fastsSince = nowUtc.AddDays(-Days);
            var fasts = db.Fasts.AsNoTracking().Where(f => ids.Contains(f.UserId) && f.EndTime != null && f.EndTime >= fastsSince).ToList();
            var maxes = db.OneRepMaxes.AsNoTracking()
                .Where(m => ids.Contains(m.UserId) && m.IncludeInGoals)
                .Select(m => new { m.UserId, m.ExerciseId, m.Date, m.DateAdded, m.Weight })
                .ToList();

            var items = new List<KeyValuePair<DateTime, FeedItemView>>();

            foreach (var personId in ids)
            {
                string username;
                if (!names.TryGetValue(personId, out username)) continue;

                bool isMe = personId == me.Id;
                FriendSettings share;
                if (!settings.TryGetValue(personId, out share)) share = new FriendSettings { UserId = personId };
                bool activity = isMe || share.ShareActivity;
                bool strength = isMe || share.ShareStrength;
                bool shareGoals = isMe || share.ShareGoals;
                bool bodyweight = isMe || share.ShareBodyweight;
                bool fasting = isMe || share.ShareFasting;

                var mine = sessions.Where(s => s.UserId == personId).ToList();

                // Sessions and PRs
                if (activity || strength)
                {
                    foreach (var group in mine.GroupBy(s => s.ExerciseId))
                    {
                        Exercise exercise;
                        exercises.TryGetValue(group.Key, out exercise);
                        var exerciseName = exercise == null ? "a lift" : exercise.Name;
                        double bestSoFar = 0;

                        foreach (var s in group.OrderBy(x => x.SortKey).ThenBy(x => x.Id))
                        {
                            var best = BestSet(sets[s.Id]);
                            bool isPr = best != null && bestSoFar > 0 && best.Estimate > bestSoFar + 0.001;
                            if (best != null && best.Estimate > bestSoFar) bestSoFar = best.Estimate;

                            if (s.Day < since || s.Day > today) continue;

                            if (activity)
                            {
                                bool showPr = isPr && strength;
                                items.Add(new KeyValuePair<DateTime, FeedItemView>(s.SortKey, new FeedItemView
                                {
                                    Type = "session",
                                    Username = username,
                                    IsMine = isMe,
                                    WhenIso = Iso(s.Day),
                                    SessionId = s.UniqueId,
                                    IsPr = showPr,
                                    Title = exerciseName,
                                    Detail = SessionDetail(best, sets[s.Id].Count(), showPr),
                                }));
                            }
                            else if (isPr)
                            {
                                items.Add(new KeyValuePair<DateTime, FeedItemView>(s.SortKey, new FeedItemView
                                {
                                    Type = "pr",
                                    Username = username,
                                    IsMine = isMe,
                                    WhenIso = Iso(s.Day),
                                    SessionId = s.UniqueId,
                                    IsPr = true,
                                    Title = "New PR on " + exerciseName,
                                    Detail = SetText(best) + " · est. " + Kg(best.Estimate) + " one rep max",
                                }));
                            }
                        }
                    }
                }

                // Goals achieved
                if (shareGoals)
                {
                    var data = new GoalTrainingData();
                    foreach (var s in mine)
                    {
                        data.Sessions.Add(new GoalTrainingData.SessionData { ExerciseId = s.ExerciseId, Date = s.Day, Sets = sets[s.Id].ToList() });
                    }
                    data.Maxes = maxes.Where(m => m.UserId == personId)
                        .Select(m => new GoalTrainingData.MaxData { ExerciseId = m.ExerciseId, Date = (m.Date ?? m.DateAdded ?? DateTime.Now).Date, Weight = m.Weight })
                        .ToList();

                    foreach (var goal in goals.Where(g => g.UserId == personId))
                    {
                        if (goal.GoalType == GoalType.Bodyweight && !bodyweight) continue;

                        Exercise exercise = null;
                        if (goal.ExerciseId.HasValue) exercises.TryGetValue(goal.ExerciseId.Value, out exercise);
                        var built = GoalProgress.Build(goal, exercise, data, today);
                        if (!built.IsAchieved || built.AchievedDateIso == null || string.CompareOrdinal(built.AchievedDateIso, sinceIso) < 0) continue;

                        var day = DateTime.ParseExact(built.AchievedDateIso, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                        items.Add(new KeyValuePair<DateTime, FeedItemView>(day.AddHours(23).AddMinutes(59), new FeedItemView
                        {
                            Type = "goal",
                            Username = username,
                            IsMine = isMe,
                            WhenIso = built.AchievedDateIso,
                            Title = "Achieved a goal",
                            Detail = built.Title,
                        }));
                    }
                }

                // Fasts finished
                if (fasting)
                {
                    foreach (var fast in fasts.Where(f => f.UserId == personId))
                    {
                        var hours = (fast.EndTime.Value - fast.StartTime).TotalHours;
                        if (hours <= 0) continue;
                        bool reached = hours >= fast.TargetHours;

                        items.Add(new KeyValuePair<DateTime, FeedItemView>(fast.EndTime.Value.ToLocalTime(), new FeedItemView
                        {
                            Type = "fast",
                            Username = username,
                            IsMine = isMe,
                            WhenIso = fast.EndTime.Value.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                            Title = "Finished a " + Hours(hours) + " fast",
                            Detail = (string.IsNullOrWhiteSpace(fast.Name) ? "" : fast.Name.Trim() + " · ") +
                                     (reached ? "Reached the " + fast.TargetHours + "h target" : "Target was " + fast.TargetHours + "h"),
                        }));
                    }
                }
            }

            var feed = new FriendFeedView { Reactions = KudosReactions.All.ToList() };
            feed.Items = items.OrderByDescending(i => i.Key).Take(MaxItems).Select(i => i.Value).ToList();

            var idsByUniqueId = sessions.Where(s => s.UniqueId != null)
                .GroupBy(s => s.UniqueId)
                .ToDictionary(g => g.Key, g => g.First().Id);
            AddKudos(db, me, feed.Items, idsByUniqueId);
            return feed;
        }

        /// <summary>
        /// Whether <paramref name="viewerId"/> may see (and react to) the session: it belongs to an
        /// accepted friend who shares activity, or shares strength and the session is a PR.
        /// </summary>
        public static bool CanReactTo(DataContext db, int viewerId, Session session)
        {
            if (session.UserId == viewerId) return false;
            if (!AcceptedFriendIds(db, viewerId).Contains(session.UserId)) return false;

            var share = FriendStats.SettingsOrDefault(db, session.UserId);
            if (share.ShareActivity) return true;
            if (!share.ShareStrength) return false;

            // Strength only: just PRs are visible. Check this session beat every earlier one of the exercise.
            var day = (session.Date ?? session.DateAdded ?? DateTime.Now).Date;
            var earlier = db.Sessions.AsNoTracking()
                .Where(s => s.UserId == session.UserId && s.ExerciseId == session.ExerciseId && s.Id != session.Id)
                .Select(s => new { s.Id, s.Date, s.DateAdded })
                .ToList()
                .Where(s => (s.Date ?? s.DateAdded ?? DateTime.Now).Date < day ||
                            ((s.Date ?? s.DateAdded ?? DateTime.Now).Date == day && (s.DateAdded ?? DateTime.MinValue) < (session.DateAdded ?? DateTime.MinValue)))
                .Select(s => s.Id)
                .ToList();

            var setRows = db.Sets.AsNoTracking()
                .Where(s => s.SessionId == session.Id || earlier.Contains(s.SessionId))
                .Select(s => new { s.SessionId, s.Weight, s.Reps })
                .ToList();

            var mine = BestSet(setRows.Where(s => s.SessionId == session.Id).Select(s => new KeyValuePair<int, int>(s.Weight, s.Reps)));
            var before = BestSet(setRows.Where(s => s.SessionId != session.Id).Select(s => new KeyValuePair<int, int>(s.Weight, s.Reps)));
            return mine != null && before != null && mine.Estimate > before.Estimate + 0.001;
        }

        public static List<int> AcceptedFriendIds(DataContext db, int userId)
        {
            return db.Friendships.AsNoTracking()
                .Where(f => f.Status == FriendshipStatus.Accepted && (f.RequesterId == userId || f.AddresseeId == userId))
                .Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId)
                .ToList();
        }

        /// <summary>Counts, your own reaction, and (on your own sessions) who reacted.</summary>
        public static void AddKudos(DataContext db, User me, List<FeedItemView> items, Dictionary<string, int> sessionIdsByUniqueId)
        {
            var wanted = items.Where(i => i.SessionId != null && sessionIdsByUniqueId.ContainsKey(i.SessionId))
                .Select(i => sessionIdsByUniqueId[i.SessionId]).Distinct().ToList();
            if (wanted.Count == 0) return;

            var kudos = db.Kudos.AsNoTracking()
                .Where(k => wanted.Contains(k.SessionId))
                .Select(k => new { k.SessionId, k.UserId, k.Reaction, k.DateModified, k.DateAdded })
                .ToList();
            if (kudos.Count == 0) return;

            var giverIds = kudos.Select(k => k.UserId).Distinct().ToList();
            var giverNames = db.Users.AsNoTracking().Where(u => giverIds.Contains(u.Id)).Select(u => new { u.Id, u.Username }).ToList().ToDictionary(u => u.Id, u => u.Username);
            var bySession = kudos.ToLookup(k => k.SessionId);

            foreach (var item in items)
            {
                int id;
                if (item.SessionId == null || !sessionIdsByUniqueId.TryGetValue(item.SessionId, out id)) continue;
                var rows = bySession[id].ToList();
                if (rows.Count == 0) continue;

                item.Kudos = KudosReactions.All
                    .Select(r => new KudosCountView { Reaction = r, Count = rows.Count(k => k.Reaction == r) })
                    .Where(c => c.Count > 0)
                    .ToList();
                item.MyReaction = rows.Where(k => k.UserId == me.Id).Select(k => k.Reaction).FirstOrDefault();

                if (item.IsMine)
                {
                    item.KudosFrom = rows.OrderByDescending(k => k.DateModified ?? k.DateAdded)
                        .Where(k => giverNames.ContainsKey(k.UserId))
                        .Select(k => giverNames[k.UserId])
                        .Take(10)
                        .ToList();
                }
            }
        }

        private static Best BestSet(IEnumerable<KeyValuePair<int, int>> sets)
        {
            Best best = null;
            int count = 0;
            foreach (var set in sets)
            {
                count++;
                if (set.Key <= 0 || set.Value <= 0) continue;
                double estimate = set.Key * GoalProgress.EpleyFactor(set.Value);
                if (best == null || estimate > best.Estimate)
                {
                    best = new Best { Estimate = estimate, Weight = set.Key, Reps = set.Value };
                }
            }
            if (best != null) best.Sets = count;
            return best;
        }

        private static string SessionDetail(Best best, int setCount, bool isPr)
        {
            var text = setCount == 1 ? "1 set" : setCount + " sets";
            if (best == null) return text;
            text += " · best " + SetText(best);
            if (isPr) text += " · est. " + Kg(best.Estimate) + " one rep max";
            return text;
        }

        private static string SetText(Best best)
        {
            return best.Reps <= 1 ? best.Weight + " kg" : best.Weight + " kg × " + best.Reps;
        }

        private static string Kg(double value)
        {
            return Math.Round(value, 1).ToString("0.#", CultureInfo.InvariantCulture) + " kg";
        }

        private static string Hours(double hours)
        {
            int minutes = Math.Max(1, (int)Math.Round(hours * 60));
            if (minutes < 60) return minutes + " minute";
            return (minutes / 60) + "h" + (minutes % 60 > 0 ? " " + (minutes % 60) + "m" : "");
        }

        private static string Iso(DateTime date)
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
    }
}
