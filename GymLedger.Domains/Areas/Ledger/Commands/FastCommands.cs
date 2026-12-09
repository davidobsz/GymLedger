using GymLedger.Domains.BaseCommands;
using GymLedger.Models.Models;
using GymLedger.Views.Areas.Ledger;
using System;
using System.Globalization;
using System.Web;

namespace GymLedger.Domains.Areas.Ledger.Commands
{
    public class AddFastCommand : ICommand<DataCommandResponse>
    {
        public AddFastView View { get; set; }
        public User UserIdentity { get; set; }

        public AddFastCommand(AddFastView view, HttpContextBase context)
        {
            this.View = view;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (View == null) throw new Exception("Fill in the fast details");
            FastCommandRules.ValidateName(View.Name);
            FastCommandRules.ValidateTarget(View.TargetHours);

            var start = FastCommandRules.ParseUtc(View.StartTimeUtc, "Start time");
            if (start.HasValue) FastCommandRules.ValidateStart(start.Value);
        }
    }

    public class EditFastCommand : ICommand<DataCommandResponse>
    {
        public EditFastView View { get; set; }
        public User UserIdentity { get; set; }

        public EditFastCommand(EditFastView view, HttpContextBase context)
        {
            this.View = view;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (View == null || string.IsNullOrEmpty(View.UniqueId)) throw new Exception("Fast not found");
            FastCommandRules.ValidateName(View.Name);
            FastCommandRules.ValidateTarget(View.TargetHours);

            var start = FastCommandRules.ParseUtc(View.StartTimeUtc, "Start time");
            if (!start.HasValue) throw new Exception("Enter when the fast started");
            FastCommandRules.ValidateStart(start.Value);

            var end = FastCommandRules.ParseUtc(View.EndTimeUtc, "End time");
            if (end.HasValue)
            {
                if (end.Value <= start.Value) throw new Exception("The end time has to be after the start time");
                if (end.Value > DateTime.UtcNow.AddMinutes(5)) throw new Exception("The end time can't be in the future");
            }
        }
    }

    /// <summary>Stops a running fast now.</summary>
    public class EndFastCommand : ICommand<DataCommandResponse>
    {
        public string UniqueId { get; set; }
        public User UserIdentity { get; set; }

        public EndFastCommand(string uniqueId, HttpContextBase context)
        {
            this.UniqueId = uniqueId;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (string.IsNullOrEmpty(UniqueId)) throw new Exception("Fast not found");
        }
    }

    public class DeleteFastCommand : ICommand<DataCommandResponse>
    {
        public string UniqueId { get; set; }
        public User UserIdentity { get; set; }

        public DeleteFastCommand(string uniqueId, HttpContextBase context)
        {
            this.UniqueId = uniqueId;
            this.UserIdentity = GymLedger.Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
        }

        public void ValidateMe()
        {
            if (string.IsNullOrEmpty(UniqueId)) throw new Exception("Fast not found");
        }
    }

    internal static class FastCommandRules
    {
        public const int MaxTargetHours = 168; // 7 days
        public const int MaxRunningFasts = 20;

        public static void ValidateName(string name)
        {
            if (name != null && name.Trim().Length > 50) throw new Exception("Keep the name to 50 characters or fewer");
        }

        public static void ValidateTarget(int hours)
        {
            if (hours < 1 || hours > MaxTargetHours) throw new Exception("Pick a fasting length between 1 and " + MaxTargetHours + " hours");
        }

        public static void ValidateStart(DateTime startUtc)
        {
            if (startUtc > DateTime.UtcNow.AddMinutes(5)) throw new Exception("The start time can't be in the future");
            if (startUtc < DateTime.UtcNow.AddDays(-30)) throw new Exception("The start time can't be more than 30 days ago");
        }

        /// <summary>
        /// Reads an ISO 8601 time sent by the browser (e.g. "2026-12-09T08:00:00.000Z") as UTC.
        /// Empty gives null. A time without an offset is taken as UTC.
        /// </summary>
        public static DateTime? ParseUtc(string value, string label)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            DateTimeOffset parsed;
            if (!DateTimeOffset.TryParse(value.Trim(), CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out parsed))
            {
                throw new Exception(label + " isn't a valid date and time");
            }

            // Whole seconds are plenty for a fasting timer
            var utc = parsed.UtcDateTime;
            return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, utc.Second, DateTimeKind.Utc);
        }
    }
}
