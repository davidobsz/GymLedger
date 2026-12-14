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
