using System.Web;
using System.Web.Optimization;

namespace GymLedger.Web
{
    public class BundleConfig
    {
        // For more information on bundling, visit https://go.microsoft.com/fwlink/?LinkId=301862
        public static void RegisterBundles(BundleCollection bundles)
        {
            bundles.Add(new ScriptBundle("~/bundles/jquery").Include(
                        "~/Scripts/jquery-{version}.js"));

            bundles.Add(new ScriptBundle("~/bundles/jqueryval").Include(
                        "~/Scripts/jquery.validate*"));

            // Use the development version of Modernizr to develop with and learn from. Then, when you're
            // ready for production, use the build tool at https://modernizr.com to pick only the tests you need.
            bundles.Add(new ScriptBundle("~/bundles/modernizr").Include(
                        "~/Scripts/modernizr-*"));

            // The bundle build includes Popper, which dropdowns and tooltips need
            bundles.Add(new Bundle("~/bundles/bootstrap").Include(
                      "~/Scripts/bootstrap.bundle.js"));

            // Plain Bundle: the built-in CSS minifier can't parse CSS variables (--gl-*) and fails on publish
            bundles.Add(new Bundle("~/Content/css").Include(
                      "~/Content/bootstrap.css",
                      "~/Content/site.css",
                      "~/Content/bootstrap-table.min.css"));

            // Shared UI helpers (toasts, confirm dialogs, AJAX forms) and display preferences (kg/lb, dark mode).
            // Must load before account/site scripts.
            bundles.Add(new ScriptBundle("~/bundles/ui").Include(
                "~/Scripts/Site/ui.js",
                "~/Scripts/Site/prefs.js"));

            bundles.Add(new ScriptBundle("~/bundles/account").Include(
                "~/Scripts/Site/Account/Account.js"
                ));
            bundles.Add(new ScriptBundle("~/bundles/site").Include(
                "~/Scripts/bootstrap-table.min.js",
                "~/Scripts/Site/site.js",
                "~/Scripts/Ledger/chart.js",
                "~/Scripts/Site/goals.js",
                "~/Scripts/Site/fasting.js",
                "~/Scripts/Site/cardio.js",
                "~/Scripts/Site/cardio-track.js",
                "~/Scripts/Site/friends.js",
                "~/Scripts/Site/dashboard.js",
                "~/Scripts/Site/plates.js",
                "~/Scripts/Site/Profile/profile.js"
                ));
        }
    }

    /// <summary>
    /// Renders bundles like Scripts.Render / Styles.Render, but in debug mode (where bundling is off and
    /// each file is linked on its own, without the ?v= hash a release bundle gets) it adds
    /// ?v=&lt;last write time&gt; to every file. Browsers then fetch a changed site.js or Site.css
    /// straight away, instead of running a stale cached copy that breaks new features.
    /// </summary>
    public static class Assets
    {
        private const string ScriptTag = "<script src=\"{0}\"></script>";
        private const string StyleTag = "<link href=\"{0}\" rel=\"stylesheet\"/>";

        public static IHtmlString Scripts(string bundlePath)
        {
            return Render(bundlePath, ScriptTag, () => System.Web.Optimization.Scripts.Render(bundlePath));
        }

        public static IHtmlString Styles(string bundlePath)
        {
            return Render(bundlePath, StyleTag, () => System.Web.Optimization.Styles.Render(bundlePath));
        }

        private static IHtmlString Render(string bundlePath, string tagFormat, System.Func<IHtmlString> optimized)
        {
            if (BundleTable.EnableOptimizations)
            {
                return optimized(); // release: one bundled file with a content hash already
            }

            var html = new System.Text.StringBuilder();
            foreach (var virtualPath in BundleResolver.Current.GetBundleContents(bundlePath) ?? new string[0])
            {
                string url = VirtualPathUtility.ToAbsolute(virtualPath);
                string physical = System.Web.Hosting.HostingEnvironment.MapPath(virtualPath);
                if (physical != null && System.IO.File.Exists(physical))
                {
                    url += "?v=" + System.IO.File.GetLastWriteTimeUtc(physical).Ticks.ToString("x");
                }
                html.AppendFormat(tagFormat, HttpUtility.HtmlAttributeEncode(url)).AppendLine();
            }
            return new HtmlString(html.ToString());
        }
    }
}
