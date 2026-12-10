using System;
using System.Linq;
using System.Web.Mvc;

/// <summary>
/// Global filter: when a POST's model fails its validation attributes (lengths, ranges, required
/// fields on the view models), the action doesn't run and the page gets the first problem as
/// { success = false, responseText }, the shape every AJAX form here already shows as a toast.
/// Commands still do their own checks on top; this catches oversized or out-of-range input early,
/// including on actions that don't check ModelState themselves.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class ValidateModelOnPostAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        var request = filterContext.HttpContext.Request;
        if (!string.Equals(request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase)) return;

        var modelState = filterContext.Controller.ViewData.ModelState;
        if (modelState.IsValid) return;

        var message = modelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? null : e.ErrorMessage)
            .FirstOrDefault(m => m != null)
            ?? "Some of the values you entered aren't valid. Please check them and try again.";

        filterContext.Result = new JsonResult
        {
            Data = new { success = false, responseText = message },
            JsonRequestBehavior = JsonRequestBehavior.DenyGet
        };
    }
}
