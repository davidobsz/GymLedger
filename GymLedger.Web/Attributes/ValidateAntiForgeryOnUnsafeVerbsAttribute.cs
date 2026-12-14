using System;
using System.Web.Helpers;
using System.Web.Mvc;

/// <summary>
/// Global filter that validates the anti-forgery token on every POST, PUT, PATCH and DELETE.
///
/// The token is accepted from either:
///  - the "__RequestVerificationToken" form field (rendered by @Html.AntiForgeryToken()), or
///  - the "RequestVerificationToken" request header, which _Layout.cshtml adds to every non-GET jQuery AJAX call.
///
/// Use [SkipAntiForgery] on an action or controller only if it must accept cross-site posts.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class ValidateAntiForgeryOnUnsafeVerbsAttribute : FilterAttribute, IAuthorizationFilter
{
    public const string HeaderName = "RequestVerificationToken";
    private const string FormFieldName = "__RequestVerificationToken";

    public void OnAuthorization(AuthorizationContext filterContext)
    {
        if (filterContext == null) throw new ArgumentNullException(nameof(filterContext));

        var request = filterContext.HttpContext.Request;
        var method = request.HttpMethod;

        if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(method, "HEAD", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(method, "OPTIONS", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (filterContext.ActionDescriptor.IsDefined(typeof(SkipAntiForgeryAttribute), true) ||
            filterContext.ActionDescriptor.ControllerDescriptor.IsDefined(typeof(SkipAntiForgeryAttribute), true))
        {
            return;
        }

        try
        {
            var headerToken = request.Headers[HeaderName];

            if (!string.IsNullOrEmpty(headerToken) && string.IsNullOrEmpty(request.Form[FormFieldName]))
            {
                var cookie = request.Cookies[AntiForgeryConfig.CookieName];
                AntiForgery.Validate(cookie?.Value, headerToken);
            }
            else
            {
                // Reads the cookie and the form field; throws if either is missing or wrong
                AntiForgery.Validate();
            }
        }
        catch (HttpAntiForgeryException)
        {
            // The action never runs. The site's AJAX handlers show responseText for success = false.
            if (request.IsAjaxRequest())
            {
                filterContext.Result = new JsonResult
                {
                    Data = new { success = false, responseText = "Your session has expired. Please refresh the page and try again." },
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                };
            }
            else
            {
                filterContext.Result = new HttpStatusCodeResult(400, "Invalid or missing anti-forgery token");
            }
        }
    }
}

/// <summary>Opts an action or controller out of <see cref="ValidateAntiForgeryOnUnsafeVerbsAttribute"/>.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class SkipAntiForgeryAttribute : Attribute
{
}
