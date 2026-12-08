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

            bundles.Add(new Bundle("~/bundles/bootstrap").Include(
                      "~/Scripts/bootstrap.js"));

            bundles.Add(new StyleBundle("~/Content/css").Include(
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
                "~/Scripts/Site/site.js",
                "~/Scripts/bootstrap-table.min.js",
                "~/Scripts/Ledger/chart.js",
                "~/Scripts/Site/Profile/profile.js"
                ));

            bundles.Add(new ScriptBundle("~/bundles/growl").Include(
                "~/Scripts/jquery.growl.js"));

            bundles.Add(new StyleBundle("~/Content/growl").Include(
            "~/Content/jquery.growl.css"));
        }
    }
}
