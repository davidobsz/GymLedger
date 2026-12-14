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
        public ActionResult Fasting()
        {
            return View("Fasting");
        }

        [HttpGet]
        public JsonResult GetFasts()
        {
            try
            {
                var response = LedgerFactory.GetFastsQueryHandler(new GetFastsQuery(this.HttpContext)).Get();
                return Json(new { success = true, total = response.Fasts.Count, rows = response.Fasts, serverNowUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture) }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public PartialViewResult AddFastPartial()
        {
            return PartialView("_AddFast", new AddFastView { TargetHours = 16 });
        }

        [HttpPost]
        public JsonResult AddFast(AddFastView view)
        {
            try
            {
                var response = LedgerFactory.AddFastCommandHandler(new AddFastCommand(view, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpGet]
        public ActionResult GetFastDetails(string uniqueId)
        {
            try
            {
                var response = LedgerFactory.GetFastQueryHandler(new GetFastQuery(this.HttpContext, uniqueId)).Get();
                return PartialView("_FastDetail", response);
            }
            catch (Exception)
            {
                return HttpNotFound();
            }
        }

        [HttpPost]
        public JsonResult EditFast(EditFastView view)
        {
            try
            {
                var response = LedgerFactory.EditFastCommandHandler(new EditFastCommand(view, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpPost]
        public JsonResult EndFast(string uniqueId)
        {
            try
            {
                var response = LedgerFactory.EndFastCommandHandler(new EndFastCommand(uniqueId, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpPost]
        public JsonResult DeleteFast(string uniqueId)
        {
            try
            {
                var response = LedgerFactory.DeleteFastCommandHandler(new DeleteFastCommand(uniqueId, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }
    }
}
