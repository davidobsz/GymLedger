using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger.QueryHandlers
{
    public class GetProgressHintQueryValidator : IQueryHandler<GetProgressHintQuery, ProgressHintView>
    {
        readonly IQueryHandler<GetProgressHintQuery, ProgressHintView> decorated;
        GetProgressHintQuery Query;

        public GetProgressHintQueryValidator(IQueryHandler<GetProgressHintQuery, ProgressHintView> decorated, GetProgressHintQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public ProgressHintView Get()
        {
            Query.ValidateMe();
            return this.decorated.Get();
        }
    }

    public class GetProgressHintQueryHandler : IQueryHandler<GetProgressHintQuery, ProgressHintView>
    {
        GetProgressHintQuery Query;

        public GetProgressHintQueryHandler(GetProgressHintQuery query)
        {
            this.Query = query;
        }

        public ProgressHintView Get()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);
                if (user == null) throw new UnauthorizedAccessException("Please log in again");

                // Only your own exercises
                var exercise = db.Exercises.AsNoTracking().FirstOrDefault(e => e.Name == this.Query.ExerciseName && e.UserId == user.Id);
                if (exercise == null) return new ProgressHintView { HasHint = false };

                return PersonalRecords.HintFor(db, user.Id, exercise.Id);
            }
        }
    }
}
