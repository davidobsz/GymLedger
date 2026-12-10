using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;

namespace GymLedger.Api.Filters
{
    /// <summary>
    /// Global filter: a request whose body fails the view models' validation attributes (lengths,
    /// ranges, required fields) gets a 400 with the first problem, before the action runs.
    /// </summary>
    public class ValidateModelAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(HttpActionContext actionContext)
        {
            var modelState = actionContext.ModelState;
            if (modelState.IsValid) return;

            var message = modelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? null : e.ErrorMessage)
                .FirstOrDefault(m => m != null)
                ?? "Invalid request.";

            actionContext.Response = actionContext.Request.CreateResponse(HttpStatusCode.BadRequest, new { Message = message });
        }
    }
}
