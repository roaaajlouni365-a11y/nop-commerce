using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Services.Orders;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;
using System.Text.Json.Nodes;

namespace Nop.Plugin.Payments.PayTabs.Controllers;

[IgnoreAntiforgeryToken]
public class PayTabsPublicController(Gateway gateway, IWorkContext work) : BasePaymentController
{
    [AcceptVerbs("GET", "POST")]
    [CheckAccessPublicStore(ignore: true)]
    public async Task<IActionResult> Return()
    {
        // A cross-site POST may not carry SameSite cookies. Redirect first, then check ownership on GET.
        if (HttpMethods.IsPost(Request.Method))
        {
            var form = await Request.ReadFormAsync();
            var reference = form["tranRef"].ToString();
            return Redirect("/Plugins/PayTabs/Return?reference=" + Uri.EscapeDataString(reference));
        }
        try
        {
            var reference = Request.Query["reference"].ToString();
            var order = await gateway.ConfirmAsync(reference);
            if (order is null) return Content("Payment could not be verified. Your order has not been marked paid. Open My account > Orders to check or retry.");
            var customer = await work.GetCurrentCustomerAsync();
            if (customer.Id != order.CustomerId) return Redirect("/login?returnUrl=" + Uri.EscapeDataString(Request.Path + Request.QueryString));
            return Redirect("/orderdetails/" + order.Id);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
        {
            return Content("PayTabs verification is temporarily unavailable. Your order remains pending until payment is verified. Check My account > Orders.");
        }
    }

    [HttpPost, CheckAccessPublicStore(ignore: true), RequestSizeLimit(65536)]
    public async Task<IActionResult> Callback()
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();
        if (!Gateway.ValidSignature(body, Request.Headers["Signature"].ToString(), gateway.Key)) return Unauthorized();
        try
        {
            var json = JsonNode.Parse(body) as JsonObject;
            var order = json is null ? null : await gateway.ConfirmAsync(Gateway.Str(json, "tran_ref"));
            return order is null ? BadRequest() : Ok();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
        {
            return StatusCode(503);
        }
    }
}
