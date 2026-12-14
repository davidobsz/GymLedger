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
    public partial class LedgerController
    {
        [HttpGet]
        public ActionResult MyStats()
        {
            MyStatsView view;
            try
            {
                view = LedgerFactory.GetMyStatsQueryHandler(new GetMyStatsQuery(this.HttpContext)).Get();
            }
            catch (Exception)
            {
                view = new MyStatsView();
            }
            return View("MyStats", view);
        }

        [HttpPost]
        public ActionResult SaveMyStats(SaveMyStatsView view)
        {
            // Normally posted by site.js (AJAX, JSON back). A plain form post (script not loaded) goes back to the page.
            bool ajax = Request.IsAjaxRequest();
            try
            {
                var response = LedgerFactory.SaveMyStatsCommandHandler(new SaveMyStatsCommand(view, this.HttpContext)).Execute();
                if (!ajax) return RedirectToAction("MyStats");
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                if (!ajax) return RedirectToAction("MyStats");
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }
    }
}
