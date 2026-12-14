using GymLedger.Domains.Areas.Ledger;
using GymLedger.Domains.Areas.Ledger.Querys;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace GymLedger.Web.Controllers
{
    [CustomAuthorize]
    public class HomeController : Controller
    {
        /// <param name="welcome">1 straight after logging in: congratulate the user if they've reached their weekly training plan.</param>
        [HttpGet]
        public ActionResult Index(int? welcome)
        {
            if (welcome == 1)
            {
                try
                {
                    var stats = LedgerFactory.GetMyStatsQueryHandler(new GetMyStatsQuery(this.HttpContext)).Get();
                    ViewBag.WeeklyCongrats = stats.WeeklyCongrats;
                }
                catch (Exception)
                {
                    // Only a nicety: never block the dashboard
                }
            }
            return View();
        }

        /// <summary>The "How to use GymLedger" guide, linked from the footer. Open to everyone, signed in or not.</summary>
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Help()
        {
            return View();
        }
    }
}