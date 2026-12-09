using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Globalization;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger.QueryHandlers
{
    public class GetFastsQueryValidator : IQueryHandler<GetFastsQuery, GetFastsView>
    {
        readonly IQueryHandler<GetFastsQuery, GetFastsView> decorated;
        GetFastsQuery Query;

        public GetFastsQueryValidator(IQueryHandler<GetFastsQuery, GetFastsView> decorated, GetFastsQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public GetFastsView Get()
        {
            Query.ValidateMe();
            return this.decorated.Get();
        }
    }

    /// <summary>Running fasts (oldest first, so the one closest to finishing leads), then the 20 most recent finished ones.</summary>
    public class GetFastsQueryHandler : IQueryHandler<GetFastsQuery, GetFastsView>
    {
        GetFastsQuery Query;

        public GetFastsQueryHandler(GetFastsQuery query)
        {
            this.Query = query;
        }

        public GetFastsView Get()
        {
            using (DataContext db = new DataContext())
            {
                var view = new GetFastsView();
                var user = db.Users.FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);
                if (user == null) return view;

                var running = db.Fasts.AsNoTracking()
                    .Where(f => f.UserId == user.Id && f.EndTime == null)
                    .OrderBy(f => f.StartTime)
                    .ToList();

                var finished = db.Fasts.AsNoTracking()
                    .Where(f => f.UserId == user.Id && f.EndTime != null)
                    .OrderByDescending(f => f.EndTime)
                    .Take(20)
                    .ToList();

                view.Fasts = running.Concat(finished).Select(FastMapper.ToView).ToList();
                return view;
            }
        }
    }

    public class GetFastQueryValidator : IQueryHandler<GetFastQuery, FastView>
    {
        readonly IQueryHandler<GetFastQuery, FastView> decorated;
        GetFastQuery Query;

        public GetFastQueryValidator(IQueryHandler<GetFastQuery, FastView> decorated, GetFastQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public FastView Get()
        {
            Query.ValidateMe();
            return this.decorated.Get();
        }
    }

    public class GetFastQueryHandler : IQueryHandler<GetFastQuery, FastView>
    {
        GetFastQuery Query;

        public GetFastQueryHandler(GetFastQuery query)
        {
            this.Query = query;
        }

        public FastView Get()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);
                var fast = user == null ? null : db.Fasts.AsNoTracking().SingleOrDefault(f => f.UniqueId == this.Query.UniqueId && f.UserId == user.Id);
                if (fast == null) throw new Exception("Fast not found");

                return FastMapper.ToView(fast);
            }
        }
    }

    internal static class FastMapper
    {
        public static FastView ToView(Fast fast)
        {
            return new FastView
            {
                UniqueId = fast.UniqueId,
                Name = fast.Name,
                TargetHours = fast.TargetHours,
                StartUtc = Iso(fast.StartTime),
                EndUtc = fast.EndTime.HasValue ? Iso(fast.EndTime.Value) : null,
                IsActive = !fast.EndTime.HasValue,
            };
        }

        // EF hands DateTime back with Kind = Unspecified; these values are UTC, so mark them with Z
        private static string Iso(DateTime utc)
        {
            return utc.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) + "Z";
        }
    }
}
