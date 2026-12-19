using Microsoft.AspNetCore.Mvc;
using Nop.Web.Framework.Components;
namespace Nop.Plugin.Payments.PayTabs.Components;
public class PayTabsViewComponent : NopViewComponent
{
    public IViewComponentResult Invoke() => Content("You will be redirected to PayTabs test checkout. Use test cards only.");
}
