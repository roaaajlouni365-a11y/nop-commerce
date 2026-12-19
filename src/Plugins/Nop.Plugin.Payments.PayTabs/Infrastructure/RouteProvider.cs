using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework.Mvc.Routing;
namespace Nop.Plugin.Payments.PayTabs.Infrastructure;
public class RouteProvider : IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder routes)
    {
        routes.MapControllerRoute("PayTabsReturn", "Plugins/PayTabs/Return", new { controller = "PayTabsPublic", action = "Return" });
        routes.MapControllerRoute("PayTabsCallback", "Plugins/PayTabs/Callback", new { controller = "PayTabsPublic", action = "Callback" });
    }
    public int Priority => 10;
}
