using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Views.Areas.Ledger;

namespace GymLedger.Domains.Areas.Ledger.QueryHandlers
{
    public class GetExercisesPiechartDataQueryValidator : IQueryHandler<GetExercisesPiechartDataQuery, GetExercisesPiechartDataView>
    {
        readonly IQueryHandler<GetExercisesPiechartDataQuery, GetExercisesPiechartDataView> decorated;
        GetExercisesPiechartDataQuery Query;

        public GetExercisesPiechartDataQueryValidator(IQueryHandler<GetExercisesPiechartDataQuery, GetExercisesPiechartDataView> decorated, GetExercisesPiechartDataQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public GetExercisesPiechartDataView Get()
        {
            Query.ValidateMe();

            var response = this.decorated.Get();

            return response;
        }
    }

    public class GetExercisesPiechartDataQueryHandler : IQueryHandler<GetExercisesPiechartDataQuery, GetExercisesPiechartDataView>
    {
        internal GetExercisesPiechartDataQuery Query;

        public GetExercisesPiechartDataQueryHandler(GetExercisesPiechartDataQuery query)
        {
            Query = query;
        }

        public GetExercisesPiechartDataView Get()
        {
            using (Data.DataContext db = new Data.DataContext())
            {
                GetExercisesPiechartDataView view = new GetExercisesPiechartDataView();

                var user = db.Users.AsNoTracking().FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);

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
                    .GroupBy(s => s.ExerciseId)
                    .Select(g => new { ExerciseId = g.Key, Count = g.Count() })
                    .ToDictionary(x => x.ExerciseId, x => x.Count);

                foreach (var exercise in exercises)
                {
                    int count;
                    counts.TryGetValue(exercise.Id, out count);
                    view.Exercise.Add(exercise.Name.ToString());
                    view.Sessions.Add(count);
                }

                return view;
            }
        }
    }
}
