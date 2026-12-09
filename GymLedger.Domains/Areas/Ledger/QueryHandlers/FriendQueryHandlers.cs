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
    public class GetFriendsQueryValidator : IQueryHandler<GetFriendsQuery, FriendsView>
    {
        readonly IQueryHandler<GetFriendsQuery, FriendsView> decorated;
        GetFriendsQuery Query;

        public GetFriendsQueryValidator(IQueryHandler<GetFriendsQuery, FriendsView> decorated, GetFriendsQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public FriendsView Get()
        {
            Query.ValidateMe();
            return this.decorated.Get();
        }
    }

    public class GetFriendsQueryHandler : IQueryHandler<GetFriendsQuery, FriendsView>
    {
        GetFriendsQuery Query;

        public GetFriendsQueryHandler(GetFriendsQuery query)
        {
            this.Query = query;
        }

        public FriendsView Get()
        {
            using (DataContext db = new DataContext())
            {
                var me = db.Users.AsNoTracking().FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);
                if (me == null) throw new UnauthorizedAccessException("Please log in again");

                var settings = FriendStats.SettingsOrDefault(db, me.Id);
                var view = new FriendsView
                {
                    Me = me.Username,
                    Settings = new FriendSettingsView
                    {
                        ShareActivity = settings.ShareActivity,
                        ShareStrength = settings.ShareStrength,
                        ShareGoals = settings.ShareGoals,
                        ShareBodyweight = settings.ShareBodyweight,
                        ShareFasting = settings.ShareFasting,
                    }
                };

                var rows = db.Friendships.AsNoTracking()
                    .Where(f => f.RequesterId == me.Id || f.AddresseeId == me.Id)
                    .ToList();

                var otherIds = rows.Select(f => f.RequesterId == me.Id ? f.AddresseeId : f.RequesterId).Distinct().ToList();
                var others = db.Users.AsNoTracking().Where(u => otherIds.Contains(u.Id)).ToList().ToDictionary(u => u.Id);

                foreach (var row in rows)
                {
                    User other;
                    if (!others.TryGetValue(row.RequesterId == me.Id ? row.AddresseeId : row.RequesterId, out other)) continue;

                    if (row.Status == FriendshipStatus.Accepted)
                    {
                        view.Friends.Add(new FriendView { UniqueId = row.UniqueId, Username = other.Username, SinceIso = Iso(row.AcceptedDate ?? row.DateAdded) });
                    }
                    else if (row.AddresseeId == me.Id)
                    {
                        view.Incoming.Add(new FriendRequestView { UniqueId = row.UniqueId, Username = other.Username, SentIso = Iso(row.DateAdded) });
                    }
                    else
                    {
                        view.Outgoing.Add(new FriendRequestView { UniqueId = row.UniqueId, Username = other.Username, SentIso = Iso(row.DateAdded) });
                    }
                }

                view.Friends = view.Friends.OrderBy(f => f.Username).ToList();

                // Stats for you and your accepted friends only; pending requests see nothing
                var people = new[] { me }
                    .Concat(view.Friends.Select(f => others.Values.First(u => u.Username == f.Username)))
                    .ToList();
                view.People = FriendStats.Build(db, me.Id, people);

                return view;
            }
        }

        private static string Iso(DateTime? date)
        {
            return date.HasValue ? date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
        }
    }

    public class GetFriendRequestCountQueryValidator : IQueryHandler<GetFriendRequestCountQuery, FriendRequestCountView>
    {
        readonly IQueryHandler<GetFriendRequestCountQuery, FriendRequestCountView> decorated;
        GetFriendRequestCountQuery Query;

        public GetFriendRequestCountQueryValidator(IQueryHandler<GetFriendRequestCountQuery, FriendRequestCountView> decorated, GetFriendRequestCountQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public FriendRequestCountView Get()
        {
            Query.ValidateMe();
            return this.decorated.Get();
        }
    }

    public class GetFriendRequestCountQueryHandler : IQueryHandler<GetFriendRequestCountQuery, FriendRequestCountView>
    {
        GetFriendRequestCountQuery Query;

        public GetFriendRequestCountQueryHandler(GetFriendRequestCountQuery query)
        {
            this.Query = query;
        }

        public FriendRequestCountView Get()
        {
            using (DataContext db = new DataContext())
            {
                var username = this.Query.UserIdentity.Username;
                var meId = db.Users.Where(u => u.Username == username).Select(u => (int?)u.Id).FirstOrDefault();
                if (!meId.HasValue) return new FriendRequestCountView();

                return new FriendRequestCountView
                {
                    Count = db.Friendships.Count(f => f.AddresseeId == meId.Value && f.Status == FriendshipStatus.Pending)
                };
            }
        }
    }
}
