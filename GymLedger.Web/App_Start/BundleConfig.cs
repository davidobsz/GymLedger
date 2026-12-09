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

            // Shared UI helpers (toasts, confirm dialogs, AJAX forms). Must load before account/site scripts.
            bundles.Add(new ScriptBundle("~/bundles/ui").Include(
                "~/Scripts/Site/ui.js"));

            bundles.Add(new ScriptBundle("~/bundles/account").Include(
                "~/Scripts/Site/Account/Account.js"
                ));
            bundles.Add(new ScriptBundle("~/bundles/site").Include(
                "~/Scripts/bootstrap-table.min.js",
                "~/Scripts/Site/site.js",
                "~/Scripts/Ledger/chart.js",
                "~/Scripts/Site/goals.js",
                "~/Scripts/Site/fasting.js",
                "~/Scripts/Site/friends.js",
                "~/Scripts/Site/dashboard.js",
                "~/Scripts/Site/Profile/profile.js"
                ));
        }
    }
}
