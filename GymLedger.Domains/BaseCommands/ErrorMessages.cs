using System;
using System.Diagnostics;

namespace GymLedger.Domains.BaseCommands
{
    /// <summary>
    /// Turns an exception into a message that is safe to show to the user.
    ///
    /// Validators and handlers report expected problems ("This session does not exist",
    /// "Username or password incorrect") by throwing a plain <see cref="Exception"/>, and those
    /// messages are shown as-is. Anything else (null references, SQL/EF errors, config errors)
    /// is logged with its full details and replaced by a generic message, so internals such as
    /// table names or stack details never reach the browser.
    /// </summary>
    public static class ErrorMessages
    {
        public const string Generic = "Something went wrong. Please try again.";

        public static string ForUser(Exception ex, string fallback = Generic)
        {
            if (ex == null)
            {
                return fallback;
            }

            // Deliberate, user-facing messages
            if (ex.GetType() == typeof(Exception) || ex is UnauthorizedAccessException)
            {
                return ex.Message;
            }

            Trace.TraceError("Unhandled error: {0}", ex);
            return fallback;
        }
    }
}
