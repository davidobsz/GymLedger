using System;

namespace GymLedger.Models.Models
{
    public enum Sex
    {
        NotSet = 0,
        Male = 1,
        Female = 2
    }

    /// <summary>How active someone is day to day, training included. Used for the calorie estimate.</summary>
    public enum ActivityLevel
    {
        NotSet = 0,
        /// <summary>Desk job, little exercise. x1.2</summary>
        Sedentary = 1,
        /// <summary>Light exercise 1 to 3 days a week. x1.375</summary>
        Light = 2,
        /// <summary>Moderate exercise 3 to 5 days a week. x1.55</summary>
        Moderate = 3,
        /// <summary>Hard exercise 6 to 7 days a week. x1.725</summary>
        VeryActive = 4,
        /// <summary>Physical job plus hard training. x1.9</summary>
        ExtraActive = 5
    }

    /// <summary>
    /// The "My Stats" page: one row per user, created the first time they save it.
    /// Private: friends never see height, age or sex. Bodyweight only shows to friends through the
    /// "Bodyweight" share switch (FriendSettings.ShareBodyweight), which is off by default.
    /// </summary>
    public class UserStats : BaseModel
    {
        public int UserId { get; set; }
        public User User { get; set; }

        public double? HeightCm { get; set; }

        /// <summary>Latest bodyweight in kg. Bodyweight sets and bodyweight goals use it.</summary>
        public double? WeightKg { get; set; }
        public DateTime? WeightDate { get; set; }

        /// <summary>Year of birth rather than an age, so the age stays right without editing.</summary>
        public int? BirthYear { get; set; }

        public Sex Sex { get; set; }

        /// <summary>How many days a week you plan to train. You're congratulated on login once you reach it.</summary>
        public int? TrainingDaysPerWeek { get; set; }

        public ActivityLevel ActivityLevel { get; set; }

        /// <summary>Resting heart rate (bpm), e.g. measured first thing in the morning. Used for the heart rate VO2 max estimate.</summary>
        public int? RestingHeartRate { get; set; }

        /// <summary>Known maximum heart rate (bpm). When empty, the highest one logged on cardio or 208 - 0.7 x age is used.</summary>
        public int? MaxHeartRate { get; set; }
    }
}
