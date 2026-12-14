using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymLedger.Domains.Areas.Ledger.QueryHandlers
{
    public class GetSetsBarchartDataQueryValidator : IQueryHandler<GetSetsBarchartDataQuery, GetSetsBarchartDataView>
    {
        readonly IQueryHandler<GetSetsBarchartDataQuery, GetSetsBarchartDataView> decorated;
        GetSetsBarchartDataQuery Query;

        public GetSetsBarchartDataQueryValidator(IQueryHandler<GetSetsBarchartDataQuery, GetSetsBarchartDataView> decorated, GetSetsBarchartDataQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public GetSetsBarchartDataView Get()
        {
            Query.ValidateMe();

            var response = this.decorated.Get();

            return response;
        }
    }

    public class GetSetsBarchartDataQueryHandler : IQueryHandler<GetSetsBarchartDataQuery, GetSetsBarchartDataView>
    {
        internal GetSetsBarchartDataQuery Query;

        public GetSetsBarchartDataQueryHandler(GetSetsBarchartDataQuery query)
        {
            Query = query;
        }

        public GetSetsBarchartDataView Get()
        {
            using (Data.DataContext db = new Data.DataContext())
            {
                GetSetsBarchartDataView view = new GetSetsBarchartDataView();

                var user = db.Users.AsNoTracking().FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);

                if (user == null) return view;

                // Get the dates from the query and filter the exercises by the date range if provided
                DateTime? startDate = Query.DatesReport?.StartDate;
                DateTime? endDate = Query.DatesReport?.EndDate;

                var exercises = db.Exercises.AsNoTracking().Where(e => e.User.Id == user.Id).Select(e => new { e.Id, e.Name }).ToList();

                // One grouped count for all exercises (this used to run a count query per exercise)
                var sessionsQuery = db.Sessions.Where(s => s.UserId == user.Id);
                if (startDate.HasValue)
                {
                    sessionsQuery = sessionsQuery.Where(s => s.Date >= startDate.Value);
                }
                if (endDate.HasValue)
                {
                    sessionsQuery = sessionsQuery.Where(s => s.Date <= endDate.Value);
                }
                var counts = sessionsQuery
                    .SelectMany(s => s.Sets)
                    .GroupBy(set => set.Session.ExerciseId)
                    .Select(g => new { ExerciseId = g.Key, Count = g.Count() })
                    .ToDictionary(x => x.ExerciseId, x => x.Count);

                foreach (var exercise in exercises)
                {
                    int totalSets;
                    counts.TryGetValue(exercise.Id, out totalSets);
                    view.Exercise.Add(exercise.Name.ToString());
                    view.Sets.Add(totalSets);
                }

                return view;
            }
        }
    }
}
