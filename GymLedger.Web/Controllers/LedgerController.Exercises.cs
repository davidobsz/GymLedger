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
        public PartialViewResult AddExercisePartial()
        {
            return PartialView("_AddExercise");
        }

        [HttpPost]
        public JsonResult AddExercise(AddExerciseView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.AddExerciseCommandHandler(new AddExerciseCommand(view, this.HttpContext));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to add exercise" }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult Exercises()
        {
            return View();
        }

        [HttpGet]
        public JsonResult GetExercises()
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.GetExercisesQueryHandler(new GetExercisesQuery(this.HttpContext));
                    var response = handler.Get();

                    return Json(new { total = response.Exercises.Count, rows = response.Exercises }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to get exercises" }, JsonRequestBehavior.AllowGet);

        }

        [HttpGet]
        public ActionResult GetExerciseDetails(string uniqueId)
        {
            try
            {
                var handler = LedgerFactory.GetExerciseDetailsQueryHandler(new GetExerciseDetailQuery(this.HttpContext, uniqueId));
                var response = handler.Get();

                return PartialView("_ExerciseDetail",response);
            }
            catch (Exception ex)
            {
                // Not found or not yours: don't render the partial with a null model
                return HttpNotFound();
            }
        }

        [HttpPost] // site.js posts this form; [HttpPut] made every rename return 404
        public JsonResult EditExercise(EditExerciseView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.EditExerciseCommandHandler(new EditExerciseCommand(view, this.HttpContext));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to edit exercise" }, JsonRequestBehavior.AllowGet);

        }

        [HttpPost]
        public JsonResult DeleteExercise(DeleteExerciseView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.DeleteExerciseCommandHandler(new DeleteExerciseCommand(view, this.HttpContext));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to delete exercise" }, JsonRequestBehavior.AllowGet);

        }

        [HttpGet]
        public ActionResult ExerciseDetails(string uniqueId)
        {
            // get details for exercise from queryHanlder
            try
            {
                var handler = LedgerFactory.GetUniqueExerciseQueryHandler(new GetUniqueExerciseQuery(this.HttpContext, uniqueId));
                var response = handler.Get();

                if (response == null)
                {
                    return RedirectToAction("Exercises");
                }

                return View(response);
            }
            catch (Exception)
            {
                // Unknown exercise, or one that belongs to someone else: back to the list rather than an error page
                return RedirectToAction("Exercises");
            }
        }
    }
}
