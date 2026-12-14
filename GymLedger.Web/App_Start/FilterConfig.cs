using System.Web;
using System.Web.Mvc;

namespace GymLedger.Web
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());

            // CSRF protection for every POST/PUT/PATCH/DELETE (form field or AJAX header)
            filters.Add(new ValidateAntiForgeryOnUnsafeVerbsAttribute());

            // Lengths and ranges from the view models' validation attributes, on every POST
            filters.Add(new ValidateModelOnPostAttribute());
        }
    }
}
