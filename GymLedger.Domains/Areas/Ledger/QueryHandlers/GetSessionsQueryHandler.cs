using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger.QueryHandlers
{
    public class GetSessionsQueryValidator : IQueryHandler<GetSessionsQuery, GetSessionView>
    {
        readonly IQueryHandler<GetSessionsQuery, GetSessionView> decorated;
        GetSessionsQuery Query;

        public GetSessionsQueryValidator(IQueryHandler<GetSessionsQuery, GetSessionView> decorated, GetSessionsQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public GetSessionView Get()
        {
            Query.ValidateMe();

            var response = this.decorated.Get();

            return response;
        }
    }

    /// <summary>
    /// The sessions tables (all sessions, or one exercise's). Sorting, searching and paging happen in the
    /// database, and only the sets of the sessions on the requested page are loaded.
    /// </summary>
    public class GetSessionsQueryHandler : IQueryHandler<GetSessionsQuery, GetSessionView>
    {
        internal GetSessionsQuery Query;

        public GetSessionsQueryHandler(GetSessionsQuery query)
        {
            Query = query;
        }

        private class Row
        {
            public int Id { get; set; }
            public string UniqueId { get; set; }
            public DateTime? Date { get; set; }
            public DateTime? DateAdded { get; set; }
            public DateTime? SortDate { get; set; }
            public string Exercise { get; set; }
            public int NumOfSets { get; set; }
            public int TopWeight { get; set; }
            public int Volume { get; set; }
        }

        public GetSessionView Get()
        {
            using (Data.DataContext db = new Data.DataContext())
            {
                GetSessionView view = new GetSessionView();

                var username = this.Query.UserIdentity.Username;
                var userId = db.Users.Where(u => u.Username == username).Select(u => (int?)u.Id).SingleOrDefault();
                if (userId == null) return view;
                int uid = userId.Value;

                var sessions = db.Sessions.AsNoTracking().Where(s => s.UserId == uid);

                int? exerciseId = null;
                if (this.Query.UniqueId != "0000")
                {
                    exerciseId = db.Exercises
                        .Where(e => e.UserId == uid && e.UniqueId == this.Query.UniqueId)
                        .Select(e => (int?)e.Id)
                        .SingleOrDefault();
                    if (exerciseId == null) return view;

                    int eid = exerciseId.Value;
                    sessions = sessions.Where(s => s.ExerciseId == eid);
                }

                var rows = sessions.Select(s => new Row
                {
                    Id = s.Id,
                    UniqueId = s.UniqueId,
                    Date = s.Date,
                    DateAdded = s.DateAdded,
                    SortDate = s.Date ?? s.DateAdded,
                    Exercise = db.Exercises.Where(e => e.Id == s.ExerciseId && e.UserId == uid).Select(e => e.Name).FirstOrDefault(),
                    NumOfSets = s.Sets.Count(),
                    TopWeight = s.Sets.Max(x => (int?)x.Weight) ?? 0,
                    Volume = s.Sets.Sum(x => (int?)(x.Weight * x.Reps)) ?? 0,
                });

                if (!string.IsNullOrEmpty(this.Query.Search))
                {
                    var search = this.Query.Search;
                    rows = rows.Where(r => r.Exercise.Contains(search));
                }

                rows = SortRows(rows, this.Query.Sort, !"asc".Equals(this.Query.Order, StringComparison.OrdinalIgnoreCase));

                List<Row> page;
                if (this.Query.Limit.HasValue)
                {
                    view.Total = rows.Count();
                    page = rows.Skip(this.Query.Offset).Take(this.Query.Limit.Value).ToList();
                }
                else
                {
                    page = rows.ToList();
                    view.Total = page.Count;
                }

                // Sets for these sessions only
                var sets = db.Sets.AsNoTracking().Where(x => x.Session.UserId == uid);
                if (this.Query.Limit.HasValue)
                {
                    var ids = page.Select(r => r.Id).ToList();
                    sets = sets.Where(x => ids.Contains(x.SessionId));
                }
                else if (exerciseId.HasValue)
                {
                    int eid = exerciseId.Value;
                    sets = sets.Where(x => x.Session.ExerciseId == eid);
                }

                var setsBySession = sets
                    .Select(s => new SetView
                    {
                        SessionId = s.SessionId,
                        Reps = s.Reps,
                        SetNumber = s.SetNumber,
                        Weight = s.Weight,
                        BodyweightKg = s.BodyweightKg,
                        UniqueId = s.UniqueId
                    })
                    .ToList()
                    .ToLookup(s => s.SessionId);

                foreach (var r in page)
                {
                    var sessionSets = setsBySession[r.Id].ToList();
                    view.Sessions.Add(new SessionDetailView
                    {
                        SessionId = r.Id,
                        Exercise = r.Exercise,
                        DateAdded = r.DateAdded,
                        Date = r.Date,
                        UniqueId = r.UniqueId,
                        Sets = sessionSets,
                        NumOfSets = sessionSets.Count,
                        DateAddedAsString = DayText(r.DateAdded),
                        // A session without a date (old data, or one saved through the API) used to crash the whole list
                        DateAsString = DayText(r.Date ?? r.DateAdded),
                    });
                }

                return view;
            }
        }

        private static IQueryable<Row> SortRows(IQueryable<Row> rows, string sort, bool desc)
        {
            switch (sort)
            {
                case "Exercise":
                    return desc ? rows.OrderByDescending(r => r.Exercise).ThenByDescending(r => r.SortDate).ThenByDescending(r => r.Id)
                                : rows.OrderBy(r => r.Exercise).ThenByDescending(r => r.SortDate).ThenByDescending(r => r.Id);
                case "NumOfSets":
                    return desc ? rows.OrderByDescending(r => r.NumOfSets).ThenByDescending(r => r.SortDate).ThenByDescending(r => r.Id)
                                : rows.OrderBy(r => r.NumOfSets).ThenByDescending(r => r.SortDate).ThenByDescending(r => r.Id);
                case "TopSet":
                    return desc ? rows.OrderByDescending(r => r.TopWeight).ThenByDescending(r => r.SortDate).ThenByDescending(r => r.Id)
                                : rows.OrderBy(r => r.TopWeight).ThenByDescending(r => r.SortDate).ThenByDescending(r => r.Id);
                case "Volume":
                    return desc ? rows.OrderByDescending(r => r.Volume).ThenByDescending(r => r.SortDate).ThenByDescending(r => r.Id)
                                : rows.OrderBy(r => r.Volume).ThenByDescending(r => r.SortDate).ThenByDescending(r => r.Id);
                case "DateAddedAsString":
                    return desc ? rows.OrderByDescending(r => r.DateAdded).ThenByDescending(r => r.Id)
                                : rows.OrderBy(r => r.DateAdded).ThenBy(r => r.Id);
                default:
                    return desc ? rows.OrderByDescending(r => r.SortDate).ThenByDescending(r => r.Id)
                                : rows.OrderBy(r => r.SortDate).ThenBy(r => r.Id);
            }
        }

        private static string DayText(System.DateTime? date)
        {
            return date.HasValue ? date.Value.Day + "/" + date.Value.Month + "/" + date.Value.Year : "";
        }
    }
}
