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
        public ActionResult Cardio()
        {
            return View("Cardio");
        }

        /// <summary>The live GPS tracker. Needs HTTPS (browsers only give location to secure pages).</summary>

        [HttpGet]
        public ActionResult CardioTrack()
        {
            return View("CardioTrack");
        }

        [HttpGet]
        public JsonResult GetCardio()
        {
            try
            {
                var response = LedgerFactory.GetCardioOverviewQueryHandler(new GetCardioOverviewQuery(this.HttpContext)).Get();
                return Json(new { success = true, data = response, serverNowUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture) }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public PartialViewResult AddCardioPartial()
        {
            return PartialView("_AddCardio", new CardioDetailView { Type = "Run" });
        }

        [HttpPost]
        [ValidateInput(false)] // the notes are plain text, shown HTML-encoded; the route is numbers only
        public JsonResult AddCardio(AddCardioView view)
        {
            try
            {
                var response = LedgerFactory.AddCardioCommandHandler(new AddCardioCommand(view, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true, data = response.Data });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpGet]
        public ActionResult GetCardioDetails(string uniqueId)
        {
            try
            {
                var response = LedgerFactory.GetCardioQueryHandler(new GetCardioQuery(this.HttpContext, uniqueId)).Get();
                return PartialView("_CardioDetail", response);
            }
            catch (Exception)
            {
                return HttpNotFound();
            }
        }

        [HttpPost]
        [ValidateInput(false)]
        public JsonResult EditCardio(EditCardioView view)
        {
            try
            {
                var response = LedgerFactory.EditCardioCommandHandler(new EditCardioCommand(view, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpPost]
        public JsonResult DeleteCardio(string uniqueId)
        {
            try
            {
                var response = LedgerFactory.DeleteCardioCommandHandler(new DeleteCardioCommand(uniqueId, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }
    }
}
