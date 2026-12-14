using GymLedger.Domains.BaseCommands;
using GymLedger.Domains.Account.Commands;
using GymLedger.Domains.Account;
using GymLedger.Domains.Areas.Ledger.Commands;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using GymLedger.Domains.Areas.Ledger;
using GymLedger.Views.Areas.Ledger;
using GymLedger.Domains.Areas.Ledger.Querys;
using GymLedger.Models.Models;

namespace GymLedger.Web.Controllers
{
    [CustomAuthorize]
    public partial class LedgerController : Controller
    {
        [HttpGet]
        public ActionResult Home()
        {
            return View("Index");
        }

        // The rest of this controller is split by area into LedgerController.<Area>.cs
        // (Exercises, Sessions, OneRepMax, Goals, MyStats, Fasting, Cardio, Friends).
        // It stays one controller class so every /Ledger/... URL and Views/Ledger view is unchanged.
    }
}
