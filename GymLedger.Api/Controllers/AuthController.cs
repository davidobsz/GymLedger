using GymLedger.Domains.BaseCommands;
using GymLedger.Domains.Api;
using GymLedger.Domains.Api.Commands;
using GymLedger.Domains.Api.Auth;
using GymLedger.Views.Account.Login;
using GymLedger.Views.Account.Registration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;

namespace GymLedger.Api.Controllers
{
    /// <summary>
    /// Sign-in for apps.
    ///
    ///  - POST login        { username, password }  -> { token, refreshToken, expiresIn, message }
    ///  - POST refresh      { refreshToken }        -> a new token and a new refreshToken (the old one stops working)
    ///  - POST logout       { refreshToken }        -> signs this device out
    ///  - POST logout-all   (Authorization: Bearer)  -> signs every device out, website included
    ///
    /// Access tokens last 15 minutes; refresh before then, or when a call returns 401/"Invalid token".
    /// </summary>
    [RoutePrefix("api/auth")]
    public class AuthController : ApiController
    {
        [HttpPost]
        [Route("login")]
        public IHttpActionResult Login([FromBody] LoginAccountView view)
        {
            if (view == null || !ModelState.IsValid)
            {
                return BadRequest("Invalid request.");
            }

            try
            {
                var handler = ApiFactory.LoginApiAccountCommandHandler(new LoginApiAccountCommand(view));
                var response = handler.Execute();

                return Ok(new
                {
                    token = response.Token,
                    refreshToken = response.RefreshToken,
                    expiresIn = response.ExpiresIn,
                    message = response.Message
                });
            }
            catch (Exception ex)
            {
                return BadRequest(ErrorMessages.ForUser(ex));
            }
        }

        [HttpPost]
        [Route("refresh")]
        public IHttpActionResult Refresh([FromBody] RefreshTokenView view)
        {
            if (view == null || !ModelState.IsValid)
            {
                return BadRequest("Invalid request.");
            }

            try
            {
                var tokens = ApiAuthTokens.Refresh(view.RefreshToken);
                return Ok(new
                {
                    token = tokens.Token,
                    refreshToken = tokens.RefreshToken,
                    expiresIn = tokens.ExpiresIn
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Content(HttpStatusCode.Unauthorized, ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ErrorMessages.ForUser(ex));
            }
        }

        [HttpPost]
        [Route("logout")]
        public IHttpActionResult Logout([FromBody] RefreshTokenView view)
        {
            if (view == null || !ModelState.IsValid)
            {
                return BadRequest("Invalid request.");
            }

            try
            {
                ApiAuthTokens.Logout(view.RefreshToken);
                return Ok(new { message = "Signed out." });
            }
            catch (Exception ex)
            {
                return BadRequest(ErrorMessages.ForUser(ex));
            }
        }

        [HttpPost]
        [Route("logout-all")]
        public IHttpActionResult LogoutAll()
        {
            var token = Request.Headers.Authorization?.Parameter;
            if (token == null)
            {
                return Unauthorized();
            }

            try
            {
                ApiAuthTokens.LogoutEverywhere(token);
                return Ok(new { message = "Signed out of all devices." });
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized();
            }
            catch (Exception ex)
            {
                return BadRequest(ErrorMessages.ForUser(ex));
            }
        }

        [AllowAnonymous]
        [HttpPost]
        [Route("register")]
        public IHttpActionResult Register([FromBody] RegisterAccountView view)
        {
            if (view == null || !ModelState.IsValid)
            {
                return BadRequest("Invalid request.");
            }

            try
            {
                var handler = ApiFactory.RegisterAccountCommandHandlerApi(new RegisterAccountCommandApi(view));
                var response = handler.Execute();

                return Ok(new
                {
                    Success = true,
                    Token = response.Token,
                    message = response.Message
                });
            }
            catch (Exception ex)
            {
                return BadRequest(ErrorMessages.ForUser(ex));
            }
        }
    }
}
