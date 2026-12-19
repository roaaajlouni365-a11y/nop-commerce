using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Payments;
using Nop.Services.Configuration;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Payments.PayTabs.Controllers;

public class ConfigurationModel
{
    public int ProfileId { get; set; } = 190661;
    public string ServerKey { get; set; }
    public bool HasKey { get; set; }
    public bool Enabled { get; set; }
    public string PublicBaseUrl { get; set; }
    public string Message { get; set; }
}

[AuthorizeAdmin, Area(AreaNames.ADMIN), AutoValidateAntiforgeryToken]
public class PaymentPayTabsController(ISettingService settings, IEncryptionService encryption) : BasePaymentController
{
    [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
    public async Task<IActionResult> Configure()
    {
        var s = await settings.LoadSettingAsync<PayTabsSettings>();
        return View("~/Plugins/Payments.PayTabs/Views/Configure.cshtml", new ConfigurationModel
        {
            ProfileId = s.ProfileId, HasKey = !string.IsNullOrEmpty(s.EncryptedServerKey),
            Enabled = s.Enabled, PublicBaseUrl = s.PublicBaseUrl
        });
    }

    [HttpPost, CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        var s = await settings.LoadSettingAsync<PayTabsSettings>();
        if (model.ProfileId <= 0) ModelState.AddModelError("ProfileId", "Enter the Test Profile ID.");
        if (!string.IsNullOrWhiteSpace(model.PublicBaseUrl) &&
            (!Uri.TryCreate(model.PublicBaseUrl, UriKind.Absolute, out var uri) || uri.Scheme != "https" || !string.IsNullOrEmpty(uri.UserInfo) || uri.Query.Length > 0 || uri.Fragment.Length > 0))
            ModelState.AddModelError("PublicBaseUrl", "Use a public HTTPS base URL, or leave blank for localhost testing.");
        if (model.Enabled && string.IsNullOrWhiteSpace(model.ServerKey) && string.IsNullOrWhiteSpace(s.EncryptedServerKey))
            ModelState.AddModelError("ServerKey", "Paste the Test Server Key before enabling PayTabs.");
        if (ModelState.IsValid)
        {
            s.ProfileId = model.ProfileId;
            s.PublicBaseUrl = model.PublicBaseUrl?.Trim().TrimEnd('/') ?? "";
            s.Enabled = model.Enabled;
            if (!string.IsNullOrWhiteSpace(model.ServerKey)) s.EncryptedServerKey = encryption.EncryptText(model.ServerKey.Trim());
            await settings.SaveSettingAsync(s);
            var payment = await settings.LoadSettingAsync<PaymentSettings>();
            payment.ActivePaymentMethodSystemNames.RemoveAll(x => x == "Payments.PayTabs");
            if (s.Enabled) payment.ActivePaymentMethodSystemNames.Add("Payments.PayTabs");
            await settings.SaveSettingAsync(payment);
            TempData["PayTabsSaved"] = "PayTabs settings saved. Use test cards only.";
            return RedirectToAction(nameof(Configure));
        }
        // Never render a submitted secret back into HTML, even after validation errors.
        ModelState.Remove(nameof(model.ServerKey));
        model.ServerKey = "";
        model.HasKey = !string.IsNullOrEmpty(s.EncryptedServerKey);
        return View("~/Plugins/Payments.PayTabs/Views/Configure.cshtml", model);
    }
}
