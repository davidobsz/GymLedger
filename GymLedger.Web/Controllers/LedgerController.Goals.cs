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
        public ActionResult Goals()
        {
            return View("Goals");
        }

        [HttpGet]
        public JsonResult GetGoals()
        {
            try
            {
                var response = LedgerFactory.GetGoalsQueryHandler(new GetGoalsQuery(this.HttpContext)).Get();
                return Json(new { success = true, total = response.Goals.Count, rows = response.Goals }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public PartialViewResult AddGoalPartial()
        {
            var response = LedgerFactory.GetExercisesQueryHandler(new GetExercisesQuery(this.HttpContext)).Get();
            var exercises = response.Exercises
                .OrderBy(e => e.Name)
                .Select(e => new Exercise { Name = e.Name })
                .ToList();

            double? bodyweight = null;
            try
            {
                bodyweight = LedgerFactory.GetMyStatsQueryHandler(new GetMyStatsQuery(this.HttpContext)).Get().WeightKg;
            }
            catch (Exception)
            {
                // Optional: only fills in "Current bodyweight"
            }

            return PartialView("_AddGoal", new AddGoalView { Exercises = exercises, TargetSets = 1, TargetReps = 1, CurrentBodyweight = bodyweight });
        }

        [HttpPost]
        public JsonResult AddGoal(AddGoalView view)
        {
            try
            {
                var response = LedgerFactory.AddGoalCommandHandler(new AddGoalCommand(view, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpGet]
        public ActionResult GetGoalDetails(string uniqueId)
        {
            try
            {
                var response = LedgerFactory.GetGoalQueryHandler(new GetGoalQuery(this.HttpContext, uniqueId)).Get();
                return PartialView("_GoalDetail", response);
            }
            catch (Exception)
            {
                return HttpNotFound();
            }
        }

        [HttpPost]
        public JsonResult EditGoal(EditGoalView view)
        {
            try
            {
                var response = LedgerFactory.EditGoalCommandHandler(new EditGoalCommand(view, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpPost]
        public JsonResult DeleteGoal(string uniqueId)
        {
            try
            {
                var response = LedgerFactory.DeleteGoalCommandHandler(new DeleteGoalCommand(uniqueId, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }
    }
}
