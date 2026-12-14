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
        public ActionResult OneRepMax()
        {
            return View("OneRepMaxes");
        }

        [HttpGet]
        public JsonResult GetOneRepMaxes(string? uniqueId)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.GetOneRepMaxesQueryHandler(new GetOneRepMaxesQuery(this.HttpContext, string.IsNullOrEmpty(uniqueId) ? "0000" : uniqueId));
                    var response = handler.Get();

                    return Json(new { total = response.OneRepMaxes.Count, rows = response.OneRepMaxes }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to get one rep maxes" }, JsonRequestBehavior.AllowGet);

        }

        [HttpGet]
        public PartialViewResult AddOneRepMaxPartial()
        {
            var handler = LedgerFactory.GetExercisesQueryHandler(new GetExercisesQuery(this.HttpContext));
            var response = handler.Get();

            List<Exercise> exercises = new List<Exercise>();

            foreach (var resp in response.Exercises)
            {
                Exercise exercise = new Exercise
                {
                    Name = resp.Name
                };

                exercises.Add(exercise);
            }
            var view = new AddOneRepMaxView { Exercises = exercises };

            return PartialView("_AddOneRepMax", view);
        }

        [HttpPost]
        public JsonResult AddOneRepMax(AddOneRepMaxView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.AddOneRepMaxCommandHandler(new AddOneRepMaxCommand(view, this.HttpContext));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to add one rep max" }, JsonRequestBehavior.AllowGet);

        }

        [HttpGet]
        public ActionResult GetOneRepMaxDetails(string uniqueId)
        {
            try
            {
                var handler = LedgerFactory.GetOneRepMaxDetailQueryHandler(new GetOneRepMaxDetailQuery(this.HttpContext, uniqueId));
                var response = handler.Get();

                return PartialView("_OneRepMaxDetail", response);
            }
            catch (Exception ex)
            {
                // Not found or not yours: don't render the partial with a null model
                return HttpNotFound();
            }
        }

        [HttpPost]
        public JsonResult EditOneRepMax(EditOneRepMaxView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.EditOneRepMaxCommandHandler(new EditOneRepMaxCommand(view, this.HttpContext));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to edit one rep max" }, JsonRequestBehavior.AllowGet);

        }

        [HttpPost]
        public JsonResult DeleteOneRepMax(string uniqueid)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.DeleteOneRepMaxCommandHandler(new DeleteOneRepMaxCommand(uniqueid, this.HttpContext));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to delete one rep max" }, JsonRequestBehavior.AllowGet);

        }

        [HttpPost]
        public JsonResult CalculateOneRepMax(CalculateOneRepMaxView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.CalculateOneRepMaxCommandHandler(new CalculateOneRepMaxCommand(view, this.HttpContext));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = false, Data = response.Data }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to calculate one rep max" }, JsonRequestBehavior.AllowGet);

        }
    }
}
