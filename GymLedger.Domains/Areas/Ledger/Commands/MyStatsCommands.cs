using GymLedger.Domains.BaseCommands;
using GymLedger.Domains.BaseQuerys;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Commands
{
    public class SaveMyStatsCommand : ICommand<DataCommandResponse>
    {
        public SaveMyStatsView View { get; set; }
        public User UserIdentity { get; set; }

        public SaveMyStatsCommand(SaveMyStatsView view, HttpContextBase context)
        {
            this.View = view;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
            if (View == null) throw new Exception("Fill in your stats");

            if (View.HeightCm.HasValue && (View.HeightCm.Value < 100 || View.HeightCm.Value > 250))
                throw new Exception("Height must be between 100 and 250 cm");

            if (View.WeightKg.HasValue && (View.WeightKg.Value < 20 || View.WeightKg.Value > 400))
                throw new Exception("Bodyweight must be between 20 and 400 kg");

            int year = DateTime.Now.Year;
            if (View.BirthYear.HasValue && (View.BirthYear.Value < year - 110 || View.BirthYear.Value > year - 10))
                throw new Exception("Enter a year of birth between " + (year - 110) + " and " + (year - 10));

            if (View.TrainingDaysPerWeek.HasValue && (View.TrainingDaysPerWeek.Value < 1 || View.TrainingDaysPerWeek.Value > 7))
                throw new Exception("Training days must be between 1 and 7 a week");

            if (View.RestingHeartRate.HasValue && (View.RestingHeartRate.Value < 25 || View.RestingHeartRate.Value > 120))
                throw new Exception("Resting heart rate must be between 25 and 120 bpm");

            if (View.MaxHeartRate.HasValue && (View.MaxHeartRate.Value < 100 || View.MaxHeartRate.Value > 230))
                throw new Exception("Max heart rate must be between 100 and 230 bpm");

            if (View.RestingHeartRate.HasValue && View.MaxHeartRate.HasValue && View.MaxHeartRate.Value <= View.RestingHeartRate.Value)
                throw new Exception("Max heart rate has to be higher than your resting heart rate");

            if (!Enum.IsDefined(typeof(Sex), View.Sex)) throw new Exception("Choose a sex, or leave it as not set");
            if (!Enum.IsDefined(typeof(ActivityLevel), View.ActivityLevel)) throw new Exception("Choose an activity level");
        }
    }
}

namespace GymLedger.Domains.Areas.Ledger.Querys
{
    public class GetMyStatsQuery : IQuery<MyStatsView>
    {
        public User UserIdentity { get; set; }

        /// <summary>Also work out which exercises last used bodyweight (for the session form).</summary>
        public bool IncludeBodyweightExercises { get; set; }

        public GetMyStatsQuery(HttpContextBase httpContext, bool includeBodyweightExercises = false)
        {
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
            this.IncludeBodyweightExercises = includeBodyweightExercises;
        }

        public void ValidateMe()
        {
            if (UserIdentity == null) throw new UnauthorizedAccessException("Please log in again");
        }
    }
}
