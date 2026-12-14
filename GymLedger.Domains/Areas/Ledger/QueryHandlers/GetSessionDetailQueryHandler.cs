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
    public class GetSessionDetailQueryValidator : IQueryHandler<GetSessionDetailQuery, SessionDetailView>
    {
        readonly IQueryHandler<GetSessionDetailQuery, SessionDetailView> decorated;
        GetSessionDetailQuery Query;

        public GetSessionDetailQueryValidator(IQueryHandler<GetSessionDetailQuery, SessionDetailView> decorated, GetSessionDetailQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public SessionDetailView Get()
        {
            Query.ValidateMe();

            var response = this.decorated.Get();

            return response;
        }
    }

    public class GetSessionDetailQueryHandler : IQueryHandler<GetSessionDetailQuery, SessionDetailView>
    {
        internal GetSessionDetailQuery Query;

        public GetSessionDetailQueryHandler(GetSessionDetailQuery query)
        {
            Query = query;
        }

        public SessionDetailView Get()
        {

            using (Data.DataContext db = new Data.DataContext())
            {

                var user = db.Users.FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);

                var Session = db.Sessions
                        .Where(e => e.UniqueId == this.Query.UniqueId && e.UserId == user.Id)
                        .Include(s => s.Sets)
                        .AsNoTracking()
                        .SingleOrDefault();

                if (Session == null)
                {
                    throw new Exception("This session does not exist");
                }

                SessionDetailView view = new SessionDetailView
                {
                    Exercise = db.Exercises.Where(e => e.Id == Session.ExerciseId).FirstOrDefault().Name,
                    SessionId = Session.Id,
                    Date = Session.Date,
                    DateAdded = Session.DateAdded,
                    DateModified = Session.DateModified,
                    UniqueId = Session.UniqueId,

                };
                view.Sets = new List<SetView>();

                // for each set add it to the viewmodel
                foreach (var set in Session.Sets)
                {
                    SetView sv = new SetView
                    {
                        SessionId = set.Id,
                        UniqueId = set.UniqueId,
                        Reps = set.Reps,
                        Weight = set.Weight,
                        SetNumber = set.SetNumber,
                        BodyweightKg = set.BodyweightKg,
                    };
                    view.Sets.Add(sv);
                }

                view.Sets = view.Sets.OrderBy(s => s.SetNumber).ToList();

                // Bodyweight: the session's own bodyweight, or today's (My Stats) if it gets switched on
                var sessionBodyweight = view.Sets.Where(s => s.BodyweightKg.HasValue).Select(s => s.BodyweightKg).FirstOrDefault();
                view.UseBodyweight = sessionBodyweight.HasValue;
                view.AddExtraWeight = view.Sets.Any(s => s.BodyweightKg.HasValue && s.Weight > s.BodyweightKg.Value);
                view.BodyweightKg = sessionBodyweight ?? BodyStats.BodyweightForSets(db, user.Id);
                view.HasBodyweight = view.BodyweightKg.HasValue;

                view.ExerciseNames = db.Exercises.AsNoTracking()
                    .Where(e => e.UserId == user.Id)
                    .Select(e => e.Name)
                    .OrderBy(n => n)
                    .ToList();


                return view;
            }
        }
    }
}
