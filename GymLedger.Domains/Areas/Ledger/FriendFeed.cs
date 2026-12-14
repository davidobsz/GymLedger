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
    ///   cardio    needs Cardio (time, distance and pace only; GPS routes are never shared)
    /// Bodyweight sets (pull-ups, dips) show "bodyweight + 10 kg" with no estimate unless "Bodyweight" is shared.
    /// Kudos go on sessions and on achieved goals. Counts are shown to everyone who can see the item;
    /// the names of who reacted only to its owner.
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

            var setRows = db.Sets.AsNoTracking()
                .Where(s => ids.Contains(s.Session.UserId))
                .Select(s => new { s.SessionId, s.Weight, s.Reps, s.BodyweightKg })
                .ToList();
            var sets = setRows.ToLookup(s => s.SessionId, s => new KeyValuePair<int, int>(s.Weight, s.Reps));

            // Bodyweight sessions (pull-ups, dips): the bodyweight in their kg, hidden from friends who don't share it
            var sessionBodyweight = setRows.Where(s => s.BodyweightKg.HasValue)
                .GroupBy(s => s.SessionId)
                .ToDictionary(g => g.Key, g => g.First().BodyweightKg.Value);

            var exercises = db.Exercises.AsNoTracking().Where(e => ids.Contains(e.UserId)).ToList().ToDictionary(e => e.Id);
            var goals = db.Goals.AsNoTracking().Where(g => ids.Contains(g.UserId)).ToList();
            var fastsSince = nowUtc.AddDays(-Days);
            var fasts = db.Fasts.AsNoTracking().Where(f => ids.Contains(f.UserId) && f.EndTime != null && f.EndTime >= fastsSince).ToList();
            var maxes = db.OneRepMaxes.AsNoTracking()
                .Where(m => ids.Contains(m.UserId) && m.IncludeInGoals)
                .Select(m => new { m.UserId, m.ExerciseId, m.Date, m.DateAdded, m.Weight })
                .ToList();

            // Whole history, so "new 5K best" compares against every earlier effort
            var cardio = CardioStats.LoadRows(db, ids);
            var cardioBests = CardioStats.NewBests(cardio);
            var cardioSince = nowUtc.AddDays(-Days);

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
                bool shareCardio = isMe || share.ShareCardio;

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
                            // How much the PR beat the previous best by, for "est. 117 kg one rep max (+4 kg)"
                            double gain = isPr ? best.Estimate - bestSoFar : 0;
                            if (best != null && best.Estimate > bestSoFar) bestSoFar = best.Estimate;

                            if (s.Day < since || s.Day > today) continue;

                            int bw;
                            int? hiddenBodyweight = !bodyweight && sessionBodyweight.TryGetValue(s.Id, out bw) ? (int?)bw : null;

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
                                    Detail = SessionDetail(best, sets[s.Id].Count(), showPr, hiddenBodyweight, gain),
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
                                    Detail = hiddenBodyweight.HasValue
                                        ? SetText(best, hiddenBodyweight)
                                        : SetText(best) + " · est. " + Kg(best.Estimate) + " one rep max" + Gain(gain),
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
                    if (shareCardio) data.Cardio = cardio.Where(c => c.UserId == personId).ToList();

                    foreach (var goal in goals.Where(g => g.UserId == personId))
                    {
                        if (goal.GoalType == GoalType.Bodyweight && !bodyweight) continue;
                        // Habits are never achieved; cardio goals need cardio shared
                        if (GoalCardio.IsHabit(goal.GoalType) || (GoalCardio.IsCardio(goal.GoalType) && !shareCardio)) continue;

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
                            GoalId = goal.UniqueId,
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

                // Cardio (never the route)
                if (shareCardio)
                {
                    foreach (var c in cardio.Where(x => x.UserId == personId && x.StartUtc >= cardioSince && x.StartUtc <= nowUtc.AddMinutes(5)))
                    {
                        List<string> bests;
                        cardioBests.TryGetValue(c.Id, out bests);

                        var detail = new List<string> { CardioStats.Clock(c.Duration) };
                        var pace = CardioStats.PaceText(c.Type, c.Duration, c.Km);
                        if (pace != null) detail.Add(pace);
                        if (!string.IsNullOrWhiteSpace(c.Name)) detail.Add(c.Name.Trim());
                        if (bests != null && bests.Count > 0) detail.Add("New " + string.Join(", ", bests) + " best");

                        items.Add(new KeyValuePair<DateTime, FeedItemView>(c.StartUtc.ToLocalTime().AddSeconds(c.Duration), new FeedItemView
                        {
                            Type = "cardio",
                            Username = username,
                            IsMine = isMe,
                            WhenIso = CardioStats.Iso(c.StartUtc),
                            Title = CardioStats.Headline(c.Type, c.Duration, c.Km),
                            Detail = string.Join(" · ", detail),
                            IsPr = bests != null && bests.Count > 0,
                            CardioType = c.Type.ToString(),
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

            var goalIdsByUniqueId = goals.Where(g => g.UniqueId != null)
                .GroupBy(g => g.UniqueId)
                .ToDictionary(g => g.Key, g => g.First().Id);
            AddGoalKudos(db, me, feed.Items, goalIdsByUniqueId);
            return feed;
        }

        /// <summary>
        /// Whether <paramref name="viewerId"/> may see (and react to) the goal: it belongs to an accepted
        /// friend who shares goals, and for a bodyweight goal also shares bodyweight.
        /// </summary>
        public static bool CanReactTo(DataContext db, int viewerId, Goal goal)
        {
            if (goal.UserId == viewerId) return false;
            if (!AcceptedFriendIds(db, viewerId).Contains(goal.UserId)) return false;

            var share = FriendStats.SettingsOrDefault(db, goal.UserId);
            if (!share.ShareGoals) return false;
            return goal.GoalType != GoalType.Bodyweight || share.ShareBodyweight;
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

            var giverNames = GiverNames(db, kudos.Select(k => k.UserId));
            var bySession = kudos.ToLookup(k => k.SessionId, k => new KudosRow { UserId = k.UserId, Reaction = k.Reaction, When = k.DateModified ?? k.DateAdded });

            foreach (var item in items)
            {
                int id;
                if (item.SessionId == null || !sessionIdsByUniqueId.TryGetValue(item.SessionId, out id)) continue;
                Apply(item, bySession[id].ToList(), me, giverNames);
            }
        }

        /// <summary>The same for goal items: counts, your own reaction, and who reacted on your own goals.</summary>
        public static void AddGoalKudos(DataContext db, User me, List<FeedItemView> items, Dictionary<string, int> goalIdsByUniqueId)
        {
            var wanted = items.Where(i => i.GoalId != null && goalIdsByUniqueId.ContainsKey(i.GoalId))
                .Select(i => goalIdsByUniqueId[i.GoalId]).Distinct().ToList();
            if (wanted.Count == 0) return;

            var kudos = db.GoalKudos.AsNoTracking()
                .Where(k => wanted.Contains(k.GoalId))
                .Select(k => new { k.GoalId, k.UserId, k.Reaction, k.DateModified, k.DateAdded })
                .ToList();
            if (kudos.Count == 0) return;

            var giverNames = GiverNames(db, kudos.Select(k => k.UserId));
            var byGoal = kudos.ToLookup(k => k.GoalId, k => new KudosRow { UserId = k.UserId, Reaction = k.Reaction, When = k.DateModified ?? k.DateAdded });

            foreach (var item in items)
            {
                int id;
                if (item.GoalId == null || !goalIdsByUniqueId.TryGetValue(item.GoalId, out id)) continue;
                Apply(item, byGoal[id].ToList(), me, giverNames);
            }
        }

        private class KudosRow
        {
            public int UserId;
            public string Reaction;
            public DateTime? When;
        }

        private static Dictionary<int, string> GiverNames(DataContext db, IEnumerable<int> userIds)
        {
            var ids = userIds.Distinct().ToList();
            return db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.Username }).ToList().ToDictionary(u => u.Id, u => u.Username);
        }

        private static void Apply(FeedItemView item, List<KudosRow> rows, User me, Dictionary<int, string> giverNames)
        {
            if (rows.Count == 0) return;

            item.Kudos = KudosReactions.All
                .Select(r => new KudosCountView { Reaction = r, Count = rows.Count(k => k.Reaction == r) })
                .Where(c => c.Count > 0)
                .ToList();
            item.MyReaction = rows.Where(k => k.UserId == me.Id).Select(k => k.Reaction).FirstOrDefault();

            if (item.IsMine)
            {
                item.KudosFrom = rows.OrderByDescending(k => k.When)
                    .Where(k => giverNames.ContainsKey(k.UserId))
                    .Select(k => giverNames[k.UserId])
                    .Take(10)
                    .ToList();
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

        private static string SessionDetail(Best best, int setCount, bool isPr, int? hiddenBodyweight, double gain = 0)
        {
            var text = setCount == 1 ? "1 set" : setCount + " sets";
            if (best == null) return text;
            text += " · best " + SetText(best, hiddenBodyweight);
            // The estimate would give the bodyweight away
            if (isPr && !hiddenBodyweight.HasValue) text += " · est. " + Kg(best.Estimate) + " one rep max" + Gain(gain);
            return text;
        }

        /// <summary>" (+4 kg)": how much a PR beat the previous best estimate by.</summary>
        private static string Gain(double gain)
        {
            return gain >= 0.05 ? " (+" + Kg(gain) + ")" : "";
        }

        /// <summary>"100 kg × 5". With a hidden bodyweight: "bodyweight + 10 kg × 8", so the bodyweight isn't shown.</summary>
        private static string SetText(Best best, int? hiddenBodyweight = null)
        {
            if (hiddenBodyweight.HasValue)
            {
                int extra = best.Weight - hiddenBodyweight.Value;
                var load = extra > 0 ? "bodyweight + " + extra + " kg" : "bodyweight";
                return best.Reps <= 1 ? load : load + " × " + best.Reps;
            }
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
