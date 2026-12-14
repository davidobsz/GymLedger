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
        public PartialViewResult AddSessionPartial()
        {
            try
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
                var view = new AddSessionView { Exercises = exercises };

                // Bodyweight from My Stats, and the exercises that used it last time (ticked for you)
                try
                {
                    var stats = LedgerFactory.GetMyStatsQueryHandler(new GetMyStatsQuery(this.HttpContext, includeBodyweightExercises: true)).Get();
                    view.CurrentBodyweight = stats.WeightKg;
                    view.BodyweightExercises = stats.BodyweightExercises;
                }
                catch (Exception)
                {
                    // The form still works without them
                }

                return PartialView("_AddSession",view);
            }
            catch (Exception ex)
            {
                return PartialView("AddSession");
            }
        }

        [HttpPost]
        public JsonResult AddSession(AddSessionView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.AddSessionCommandHandler(new AddSessionCommand(view, this.HttpContext));
                    var response = handler.Execute();

                    // A new personal record gets the trophy toast instead of the plain one
                    var toastType = response.Data is PersonalRecordView ? "pr" : "success";
                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true, toastType = toastType, personalRecord = response.Data }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to add session" }, JsonRequestBehavior.AllowGet);

        }

        /// <summary>What to try next time for an exercise ("try +2 kg"), shown in the log-a-session form.</summary>
        [HttpGet]
        public JsonResult GetProgressHint(string exerciseName)
        {
            try
            {
                var handler = LedgerFactory.GetProgressHintQueryHandler(new GetProgressHintQuery(this.HttpContext, exerciseName));
                return Json(new { success = true, Data = handler.Get() }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public ActionResult Sessions()
        {
            return View();
        }

        [HttpGet]
        // The sessions tables page on the server (bootstrap-table sends offset, limit, search, sort and order).
        // Without a limit every session comes back, which the dashboard uses for its stats.
        public JsonResult GetSessions(string? uniqueId, int? offset, string? limit, string? search, string? sort, string? order)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var query = new GetSessionsQuery(this.HttpContext, string.IsNullOrEmpty(uniqueId) ? "0000" : uniqueId)
                    {
                        Offset = offset ?? 0,
                        // "All" (or anything that isn't a number) means no paging
                        Limit = int.TryParse(limit, out var pageSize) ? pageSize : (int?)null,
                        Search = search,
                        Sort = sort,
                        Order = order
                    };
                    var handler = LedgerFactory.GetSessionsQueryHandler(query);
                    var response = handler.Get();

                    return Json(new { total = response.Total, rows = response.Sessions }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to get sessions" }, JsonRequestBehavior.AllowGet);

        }

        [HttpGet]
        public ActionResult GetSessionDetails(string uniqueId)
        {
            try
            {
                var handler = LedgerFactory.GetSessionDetailsQueryHandler(new GetSessionDetailQuery(this.HttpContext, uniqueId));
                var response = handler.Get();

                return PartialView("_SessionDetail", response);
            }
            catch (Exception ex)
            {
                // Not found or not yours: don't render the partial with a null model
                return HttpNotFound();
            }
        }

        [HttpPost]
        public JsonResult EditSession(EditSessionView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.EditSessionCommandHandler(new EditSessionCommand(view, this.HttpContext));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to edit session" }, JsonRequestBehavior.AllowGet);

        }

        [HttpPost]
        public JsonResult DeleteSession(DeleteSessionView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.DeleteSessionCommandHandler(new DeleteSessionCommand(view, this.HttpContext));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to delete session" }, JsonRequestBehavior.AllowGet);

        }

        [HttpGet]
        public JsonResult GetExercisesPiechart(GetDatesReportView datesReportView)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.GetExercisesPiechartDataDetailsQueryHandler(new GetExercisesPiechartDataQuery(this.HttpContext, datesReportView));
                    var response = handler.Get();

                    return Json(new { success = true, Data = response, responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to get exercises piechart data" }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetSessionsLinechart(GetDatesReportView datesReport)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.GetSessionsLinechartDataDetailsQueryHandler(new GetSessionsLinechartDataQuery(this.HttpContext, datesReport));
                    var response = handler.Get();

                    return Json(new { success = true, Data = response }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to get sessions linechart data" }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetSetsBarchart(GetDatesReportView datesReport)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.GetSetsBarchartDataDetailsQueryHandler(new GetSetsBarchartDataQuery(this.HttpContext, datesReport));
                    var response = handler.Get();

                    return Json(new { success = true, Data = response }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to get sets barchart data" }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetExerciseSetsBarchart(GetDatesReportView datesReport, string uniqueId)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.GetExercisesSetsBarchartQueryHandler(new GetExercisesSetsBarchartQuery(this.HttpContext, datesReport, uniqueId));
                    var response = handler.Get();

                    return Json(new { success = true, Data = response }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to get sets barchart data" }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetOneRepMaxLineChart(GetDatesReportView datesReport, string uniqueId)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.GetOneRepMaxLineChartQueryHandler(new GetOneRepMaxLineChartQuery(this.HttpContext, datesReport, uniqueId));
                    var response = handler.Get();

                    return Json(new { success = true, Data = response }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to get One-Rep Max chart data" }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public JsonResult GetVolumePerSession(GetDatesReportView datesReport, string uniqueId)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.GetVolumePerSessionQueryHandler(new GetVolumePerSessionQuery(this.HttpContext, datesReport, uniqueId));
                    var response = handler.Get();

                    return Json(new { success = true, Data = response }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to get volume per session chart data" }, JsonRequestBehavior.AllowGet);
        }
    }
}
