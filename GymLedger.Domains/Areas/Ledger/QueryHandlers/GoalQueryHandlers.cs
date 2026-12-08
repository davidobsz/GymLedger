using GymLedger.Data;
using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GymLedger.Domains.Areas.Ledger.QueryHandlers
{
    public class GetGoalsQueryValidator : IQueryHandler<GetGoalsQuery, GetGoalsView>
    {
        readonly IQueryHandler<GetGoalsQuery, GetGoalsView> decorated;
        GetGoalsQuery Query;

        public GetGoalsQueryValidator(IQueryHandler<GetGoalsQuery, GetGoalsView> decorated, GetGoalsQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public GetGoalsView Get()
        {
            Query.ValidateMe();
            return this.decorated.Get();
        }
    }

    public class GetGoalsQueryHandler : IQueryHandler<GetGoalsQuery, GetGoalsView>
    {
        GetGoalsQuery Query;

        public GetGoalsQueryHandler(GetGoalsQuery query)
        {
            this.Query = query;
        }

        public GetGoalsView Get()
        {
            using (DataContext db = new DataContext())
            {
                var view = new GetGoalsView();
                var user = db.Users.FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);
                if (user == null) return view;

                var goals = db.Goals.AsNoTracking().Where(g => g.UserId == user.Id).ToList();
                if (goals.Count == 0) return view;

                var exercises = db.Exercises.AsNoTracking().Where(e => e.UserId == user.Id).ToDictionary(e => e.Id);
                var data = GoalTrainingData.Load(db, user.Id);
                var today = DateTime.Now.Date;

                foreach (var goal in goals)
                {
                    Exercise exercise = null;
                    if (goal.ExerciseId.HasValue) exercises.TryGetValue(goal.ExerciseId.Value, out exercise);
                    view.Goals.Add(GoalProgress.Build(goal, exercise, data, today));
                }

                // Active goals by nearest deadline (no deadline last), then achieved goals newest first
                view.Goals = view.Goals
                    .OrderBy(g => g.IsAchieved)
                    .ThenBy(g => g.IsAchieved ? 0 : (g.DaysLeft ?? int.MaxValue))
                    .ThenByDescending(g => g.AchievedDateIso)
                    .ThenBy(g => g.Title)
                    .ToList();

                return view;
            }
        }
    }

    public class GetGoalQueryValidator : IQueryHandler<GetGoalQuery, GoalView>
    {
        readonly IQueryHandler<GetGoalQuery, GoalView> decorated;
        GetGoalQuery Query;

        public GetGoalQueryValidator(IQueryHandler<GetGoalQuery, GoalView> decorated, GetGoalQuery query)
        {
            this.decorated = decorated;
            this.Query = query;
        }

        public GoalView Get()
        {
            Query.ValidateMe();
            return this.decorated.Get();
        }
    }

    public class GetGoalQueryHandler : IQueryHandler<GetGoalQuery, GoalView>
    {
        GetGoalQuery Query;

        public GetGoalQueryHandler(GetGoalQuery query)
        {
            this.Query = query;
        }

        public GoalView Get()
        {
            using (DataContext db = new DataContext())
            {
                var user = db.Users.FirstOrDefault(u => u.Username == this.Query.UserIdentity.Username);
                var goal = user == null ? null : db.Goals.AsNoTracking().SingleOrDefault(g => g.UniqueId == this.Query.UniqueId && g.UserId == user.Id);
                if (goal == null) throw new Exception("Goal not found");

                var exercise = goal.ExerciseId.HasValue
                    ? db.Exercises.AsNoTracking().SingleOrDefault(e => e.Id == goal.ExerciseId.Value && e.UserId == user.Id)
                    : null;

                return GoalProgress.Build(goal, exercise, GoalTrainingData.Load(db, user.Id), DateTime.Now.Date);
            }
        }
    }
}
