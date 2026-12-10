using System;

namespace GymLedger.Models.Models
{
    /// <summary>The kind of cardio. Runs drive the VO2 max estimate and best efforts.</summary>
    public enum CardioType
    {
        Run = 1,
        Walk = 2,
        Cycle = 3,
        Swim = 4,
        Row = 5,
        Hike = 6,
        Elliptical = 7,
        Other = 99
    }

    /// <summary>
    /// One cardio activity: logged by hand, or tracked live with GPS on the Cardio page.
    /// Times are stored in UTC; the browser shows them in the user's own time zone.
    /// </summary>
    public class CardioActivity : BaseModel
    {
        public int UserId { get; set; }
        public User User { get; set; }
        public string UniqueId { get; set; }

        public CardioType Type { get; set; }

        /// <summary>Optional label, e.g. "Parkrun" or "Commute".</summary>
        public string Name { get; set; }

        /// <summary>When the activity started, in UTC.</summary>
        public DateTime StartTime { get; set; }

        /// <summary>Moving time in seconds (pauses in a GPS track are left out).</summary>
        public int DurationSeconds { get; set; }

        /// <summary>Distance in km. Null for things without a distance, like an elliptical session.</summary>
        public double? DistanceKm { get; set; }

        public int? AvgHeartRate { get; set; }
        public int? MaxHeartRate { get; set; }

        /// <summary>Metres climbed, from a GPS track with altitude, or typed in.</summary>
        public int? ElevationGainM { get; set; }

        public string Notes { get; set; }

        /// <summary>
        /// Steps, typed in from a phone or watch (walks, hikes and runs only). A web page can't read the
        /// phone's step counter, so when this is empty the app estimates steps from distance and height.
        /// </summary>
        public int? Steps { get; set; }

        /// <summary>True when it was recorded live with GPS.</summary>
        public bool IsGpsTracked { get; set; }

        /// <summary>
        /// The GPS route as JSON: an array of segments (a new one after each pause), each an array of
        /// [lat, lng, seconds] points, seconds being moving time since the start. Null for manual entries.
        /// Never shown to friends: a route can give away where someone lives.
        /// </summary>
        public string RouteJson { get; set; }

        /// <summary>
        /// Fastest GPS splits over standard distances, worked out from the route when it's saved,
        /// as "metres=seconds" pairs: "1000=301.5;5000=1580". Saves reading every route for the stats.
        /// </summary>
        public string BestEfforts { get; set; }
    }
}
