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
        [HttpGet]
        public ActionResult Index()
        {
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