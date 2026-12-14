using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Security.Cryptography;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace GymLedger.Web
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            // Don't treat every int/bool/double on a view model as [Required]. Lengths and ranges come from
            // explicit attributes, and the commands check what's actually required with clearer messages.
            System.Web.Mvc.DataAnnotationsModelValidatorProvider.AddImplicitRequiredAttributeForValueTypes = false;

            // Don't advertise the MVC version (X-AspNetMvc-Version)
            MvcHandler.DisableMvcResponseHeader = true;

            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);

            // Release sets RequireHttps=true: plain-http GETs redirect to https (other verbs are refused)
            bool requireHttps;
            if (bool.TryParse(ConfigurationManager.AppSettings["RequireHttps"], out requireHttps) && requireHttps)
            {
                GlobalFilters.Filters.Add(new RequireHttpsAttribute());
            }

            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }

        private const string CspNonceKey = "GymLedger.CspNonce";

        /// <summary>
        /// This request's Content-Security-Policy nonce. An inline &lt;script&gt; only runs when it carries it:
        /// <c>&lt;script nonce="@GymLedger.Web.MvcApplication.CspNonce"&gt;</c>. Injected markup can't guess it.
        /// </summary>
        public static string CspNonce
        {
            get
            {
                var context = HttpContext.Current;
                return context == null ? string.Empty : (context.Items[CspNonceKey] as string ?? string.Empty);
            }
        }

        protected void Application_BeginRequest(object sender, EventArgs e)
        {
            var bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            string nonce = Convert.ToBase64String(bytes);
            Context.Items[CspNonceKey] = nonce;

            // Where pages may load things from. Scripts: our own files, inline blocks with this request's
            // nonce, and the version-pinned (SRI-checked) Chart.js / Leaflet CDN files. Inline styles stay
            // allowed because views use style="..." attributes. Map tiles come from OpenStreetMap.
            Response.AppendHeader("Content-Security-Policy",
                "default-src 'self'; " +
                "script-src 'self' 'nonce-" + nonce + "' https://cdn.jsdelivr.net https://unpkg.com; " +
                "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://cdn.jsdelivr.net https://unpkg.com; " +
                "font-src 'self' data: https://fonts.gstatic.com https://cdn.jsdelivr.net; " +
                "img-src 'self' data: blob: https://tile.openstreetmap.org https://unpkg.com; " +
                "connect-src 'self'; " +
                "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'");
        }
    }
}
