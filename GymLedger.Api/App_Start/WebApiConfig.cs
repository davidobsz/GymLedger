using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;

namespace GymLedger.Api
{
    public static class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            // Web API configuration and services

            // Reject bodies that break the view models' length/range attributes with a clear 400
            config.Filters.Add(new Filters.ValidateModelAttribute());

            // Web API routes
            config.MapHttpAttributeRoutes();

            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );
        }
    }
}
