using GymLedger.Domains.BaseCommands;
using GymLedger.Domains.Areas.Ledger.Commands;
using GymLedger.Domains.Areas.Ledger;
using GymLedger.Domains.Areas.Profile;
using GymLedger.Views.Areas.Ledger;
using Microsoft.Ajax.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using GymLedger.Views.Areas.Profile;
using GymLedger.Domains.Areas.Profile.Commands;

namespace GymLedger.Web.Controllers
{
    [CustomAuthorize]
    public class ProfileController : Controller
    {
        // GET: Profile
        public ActionResult Index()
        {
            return View("Index");
        }

        [HttpGet]
        public PartialViewResult AccountDetails()
        {
            var handler = ProfileFactory.AccountDetailsGetQueryHandler(new Domains.Areas.Profile.Querys.AccountDetailsGetQuery(this.HttpContext));
            var response = handler.Get();
            return PartialView("_AccountDetails", response);
        }

        [HttpGet]
        public PartialViewResult ChangePassword()
        {
            return PartialView("_ChangePassword");
        }

        [HttpPost]
        public JsonResult ChangePassword(ChangePasswordView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = ProfileFactory.ChangePasswordCommandHandler(new ChangePasswordCommand(this.HttpContext, view));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to change password" }, JsonRequestBehavior.AllowGet);
        }

        /// <summary>Signs out every browser and app, this one included.</summary>
        [HttpPost]
        public JsonResult SignOutEverywhere()
        {
            try
            {
                var me = Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
                if (me == null) throw new UnauthorizedAccessException("Please log in again");

                Domains.Account.AccountSecurity.SignOutEverywhere(me.Username);
                Helpers.CookieAuth.AuthCookieHelper.Logout();
                return Json(new { success = true, responseText = "Signed out of all devices", redirectUrl = Url.Action("Login", "Account") });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) });
            }
        }

        /// <summary>
        /// Downloads the signed-in user's data as CSV. id is sessions, onerepmaxes or cardio,
        /// e.g. /Profile/Export/cardio.
        /// </summary>
        [HttpGet]
        public ActionResult Export(string id)
        {
            var me = Helpers.CookieAuth.AuthCookieHelper.getUserIdentity();
            if (me == null) return new HttpUnauthorizedResult();

            try
            {
                var file = Domains.Account.AccountExport.Build(me.Username, id);

                // Personal data: don't let a shared browser or proxy keep a copy
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (ArgumentException)
            {
                return HttpNotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return new HttpUnauthorizedResult();
            }
        }

        [HttpGet]
        public PartialViewResult DeleteAccount()
        {
            return PartialView("_DeleteAccount");
        }

        [HttpPost]
        public JsonResult DeleteAccount(DeleteUserView view)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var handler = ProfileFactory.DeleteUserCommandHandler(new DeleteUserCommand(this.HttpContext, view));
                    var response = handler.Execute();

                    return Json(new { success = true, responseText = $"{response.Message}", responseReload = true }, JsonRequestBehavior.AllowGet);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, responseText = ErrorMessages.ForUser(ex) }, JsonRequestBehavior.AllowGet);
                }
            }
            return Json(new { success = false, responseText = "Failed to change password" }, JsonRequestBehavior.AllowGet);
        }
    }
}