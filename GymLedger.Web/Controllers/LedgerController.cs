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
    public class LedgerController : Controller
    {
        [HttpGet]
        public ActionResult Home()
        {
            return View("Index");
        }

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

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to add session" }, JsonRequestBehavior.AllowGet);

        }

        [HttpGet]
        public ActionResult Sessions()
        {
            return View();
        }

        [HttpGet]
        public JsonResult GetSessions(string? uniqueId)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = LedgerFactory.GetSessionsQueryHandler(new GetSessionsQuery(this.HttpContext, string.IsNullOrEmpty(uniqueId) ? "0000" : uniqueId));
                    var response = handler.Get();

                    return Json(new { total = response.Sessions.Count, rows = response.Sessions }, JsonRequestBehavior.AllowGet);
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

        // -------------------------------------------------------------------
        // Goals
        // -------------------------------------------------------------------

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

        // -------------------------------------------------------------------
        // My Stats
        // -------------------------------------------------------------------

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

        // -------------------------------------------------------------------
        // Fasting
        // -------------------------------------------------------------------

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

        // -------------------------------------------------------------------
        // Cardio
        // -------------------------------------------------------------------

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

        // -------------------------------------------------------------------
        // Friends
        // -------------------------------------------------------------------

        [HttpGet]
        public ActionResult Friends()
        {
            return View("Friends");
        }

        [HttpGet]
        public JsonResult GetFriends()
        {
            try
            {
                var response = LedgerFactory.GetFriendsQueryHandler(new GetFriendsQuery(this.HttpContext)).Get();
                return Json(new { success = true, data = response, serverNowUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture) }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>Requests waiting for you, for the badge on the Friends link. Called on every page, so it stays tiny.</summary>
        [HttpGet]
        public JsonResult GetFriendRequestCount()
        {
            try
            {
                var response = LedgerFactory.GetFriendRequestCountQueryHandler(new GetFriendRequestCountQuery(this.HttpContext)).Get();
                return Json(new { success = true, count = response.Count }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception)
            {
                return Json(new { success = false, count = 0 }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult SendFriendRequest(SendFriendRequestView view)
        {
            try
            {
                var response = LedgerFactory.SendFriendRequestCommandHandler(new SendFriendRequestCommand(view, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpPost]
        public JsonResult RespondFriendRequest(string uniqueId, bool accept)
        {
            try
            {
                var response = LedgerFactory.RespondFriendRequestCommandHandler(new RespondFriendRequestCommand(uniqueId, accept, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpPost]
        public JsonResult RemoveFriend(string uniqueId)
        {
            try
            {
                var response = LedgerFactory.RemoveFriendCommandHandler(new RemoveFriendCommand(uniqueId, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpPost]
        public JsonResult BlockUser(string username)
        {
            try
            {
                var response = LedgerFactory.BlockUserCommandHandler(new BlockUserCommand(username, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpPost]
        public JsonResult UnblockUser(string username)
        {
            try
            {
                var response = LedgerFactory.UnblockUserCommandHandler(new UnblockUserCommand(username, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, responseReload = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        /// <summary>Activity feed: recent sessions, PRs, goals and fasts of you and your friends.</summary>
        [HttpGet]
        public JsonResult GetFriendFeed()
        {
            try
            {
                var response = LedgerFactory.GetFriendFeedQueryHandler(new GetFriendFeedQuery(this.HttpContext)).Get();
                return Json(new { success = true, data = response }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>Kudos on a friend's session, or on their achieved goal (goalId instead). An empty reaction takes yours back.</summary>
        [HttpPost]
        public JsonResult ReactToSession(string sessionId, string goalId, string reaction)
        {
            try
            {
                var response = LedgerFactory.ReactToSessionCommandHandler(new ReactToSessionCommand(sessionId, goalId, reaction, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message, data = response.Data });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        [HttpPost]
        public JsonResult SaveFriendSettings(FriendSettingsView view)
        {
            try
            {
                var response = LedgerFactory.SaveFriendSettingsCommandHandler(new SaveFriendSettingsCommand(view, this.HttpContext)).Execute();
                return Json(new { success = true, responseText = response.Message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }
    }
}