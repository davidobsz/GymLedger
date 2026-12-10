using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Web;

namespace GymLedger.Helpers.RateLimiting
{
    /// <summary>
    /// Small in-memory sliding-window rate limiter, shared by the Web and Api sites.
    ///
    /// Keys are free text such as "login-ip:1.2.3.4" or "friend-request:user:42". Each key keeps the
    /// times of its recent hits; a key is limited once it has <c>limit</c> hits inside <c>window</c>.
    ///
    /// The counts live in this process only. That's fine for a single App Service instance; if the
    /// site is ever scaled out to several instances, each one counts separately (limits get looser,
    /// never stricter), and a restart clears them. The per-account lockout is stored in the database,
    /// so it survives both.
    /// </summary>
    public static class RateLimiter
    {
        private static readonly ConcurrentDictionary<string, Queue<DateTime>> Hits = new ConcurrentDictionary<string, Queue<DateTime>>();
        private static DateTime lastSweep = DateTime.UtcNow;
        private static readonly object SweepLock = new object();

        // Nothing here uses a window longer than this; older entries are dropped by the sweep
        private static readonly TimeSpan MaxWindow = TimeSpan.FromHours(24);

        /// <summary>True when the key already has <paramref name="limit"/> hits in the window. Doesn't add a hit.</summary>
        public static bool IsLimited(string key, int limit, TimeSpan window, out TimeSpan retryAfter)
        {
            retryAfter = TimeSpan.Zero;
            Queue<DateTime> queue;
            if (!Hits.TryGetValue(key, out queue)) return false;

            var now = DateTime.UtcNow;
            lock (queue)
            {
                Trim(queue, now, window);
                if (queue.Count < limit) return false;

                // The oldest hit inside the window has to age out before another is allowed
                var oldestInWindow = queue.ToArray()[queue.Count - limit];
                retryAfter = oldestInWindow + window - now;
                if (retryAfter < TimeSpan.Zero) retryAfter = TimeSpan.Zero;
                return true;
            }
        }

        /// <summary>Adds one hit to the key.</summary>
        public static void Record(string key)
        {
            var now = DateTime.UtcNow;
            var queue = Hits.GetOrAdd(key, k => new Queue<DateTime>());
            lock (queue)
            {
                queue.Enqueue(now);
                // Hard cap so one noisy key can't grow without bound
                while (queue.Count > 1000) queue.Dequeue();
            }
            SweepIfDue(now);
        }

        /// <summary>Checks the limit and, if there's room, records a hit. Returns false when limited.</summary>
        public static bool TryHit(string key, int limit, TimeSpan window, out TimeSpan retryAfter)
        {
            if (IsLimited(key, limit, window, out retryAfter)) return false;
            Record(key);
            return true;
        }

        /// <summary>Forgets every hit for the key (e.g. after a successful login).</summary>
        public static void Reset(string key)
        {
            Queue<DateTime> removed;
            Hits.TryRemove(key, out removed);
        }

        /// <summary>"2 minutes", "1 hour" etc., for messages. Always at least one minute.</summary>
        public static string Describe(TimeSpan wait)
        {
            if (wait.TotalMinutes >= 90) return Math.Ceiling(wait.TotalHours) + " hours";
            if (wait.TotalMinutes > 59) return "1 hour";
            int minutes = Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes));
            return minutes == 1 ? "1 minute" : minutes + " minutes";
        }

        private static void Trim(Queue<DateTime> queue, DateTime now, TimeSpan window)
        {
            while (queue.Count > 0 && queue.Peek() <= now - window) queue.Dequeue();
        }

        private static void SweepIfDue(DateTime now)
        {
            if (now - lastSweep < TimeSpan.FromMinutes(10)) return;
            lock (SweepLock)
            {
                if (now - lastSweep < TimeSpan.FromMinutes(10)) return;
                lastSweep = now;

                foreach (var pair in Hits)
                {
                    lock (pair.Value)
                    {
                        Trim(pair.Value, now, MaxWindow);
                        if (pair.Value.Count == 0)
                        {
                            Queue<DateTime> removed;
                            Hits.TryRemove(pair.Key, out removed);
                        }
                    }
                }
            }
        }
    }

    public static class ClientIp
    {
        // Set by Azure App Service on every site it runs
        private static readonly bool OnAppService = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"));

        /// <summary>
        /// The caller's IP address. On Azure App Service that's the X-Client-IP header, which App Service's
        /// front end sets and overwrites, so a client can't fake it. Anywhere else (local IIS Express) it's
        /// the connection's own address. X-Forwarded-For is never trusted: a client can fill it with anything.
        /// </summary>
        public static string Current()
        {
            try
            {
                var context = HttpContext.Current;
                if (context == null) return "unknown";

                string raw = null;
                if (OnAppService) raw = context.Request.Headers["X-Client-IP"];
                if (string.IsNullOrWhiteSpace(raw)) raw = context.Request.UserHostAddress;
                if (string.IsNullOrWhiteSpace(raw)) return "unknown";

                raw = raw.Trim();
                IPAddress parsed;
                if (IPAddress.TryParse(raw, out parsed)) return parsed.ToString();

                // "1.2.3.4:5678" (IPv4 with a port)
                int colon = raw.LastIndexOf(':');
                if (colon > 0 && raw.IndexOf(':') == colon && IPAddress.TryParse(raw.Substring(0, colon), out parsed)) return parsed.ToString();

                return raw.Length > 64 ? raw.Substring(0, 64) : raw;
            }
            catch (HttpException)
            {
                return "unknown";
            }
        }
    }
}
