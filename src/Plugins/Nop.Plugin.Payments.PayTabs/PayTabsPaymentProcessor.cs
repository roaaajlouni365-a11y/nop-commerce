using Microsoft.AspNetCore.Http;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Payments.PayTabs.Components;
using Nop.Services.Configuration;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Services.Messages;

namespace Nop.Plugin.Payments.PayTabs;
public class PayTabsPaymentProcessor : BasePlugin, IPaymentMethod
{
    private readonly PayTabsSettings _settings;
    private readonly ISettingService _settingService;
    private readonly IWebHelper _webHelper;
    private readonly Gateway _gateway;
    private readonly IHttpContextAccessor _http;
    private readonly INotificationService _notifications;
    public PayTabsPaymentProcessor(PayTabsSettings settings, ISettingService settingService,
        IWebHelper webHelper, Gateway gateway, IHttpContextAccessor http, INotificationService notifications)
    { _settings=settings; _settingService=settingService; _webHelper=webHelper; _gateway=gateway; _http=http; _notifications=notifications; }

    #region Methods
    public Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest processPaymentRequest)
    {
        if (!_settings.Enabled || string.IsNullOrWhiteSpace(_settings.EncryptedServerKey))
            return Task.FromResult(new ProcessPaymentResult { Errors = new[] { "PayTabs is not configured." } });
        return Task.FromResult(new ProcessPaymentResult { NewPaymentStatus = Nop.Core.Domain.Payments.PaymentStatus.Pending });
    }
    public async Task PostProcessPaymentAsync(PostProcessPaymentRequest postProcessPaymentRequest)
    {
        try
        {
            var target = await _gateway.StartAsync(postProcessPaymentRequest.Order);
            _http.HttpContext.Response.Redirect(target);
        }
        catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            var message = ex is InvalidOperationException ? ex.Message : "PayTabs is temporarily unavailable. Your order remains unpaid; please retry later.";
            _notifications.ErrorNotification(message);
            _http.HttpContext.Response.Redirect(_webHelper.GetStoreLocation() + "orderdetails/" + postProcessPaymentRequest.Order.Id);
        }
    }
    public Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart)
    {
        return Task.FromResult(!_settings.Enabled || string.IsNullOrWhiteSpace(_settings.EncryptedServerKey));
    }
    public Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart)
    {
        return Task.FromResult(0m);
    }
    public Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest capturePaymentRequest)
    {
        return Task.FromResult(new CapturePaymentResult { Errors = new[] { "Capture method not supported" } });
    }
    public Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest refundPaymentRequest)
    {
        return Task.FromResult(new RefundPaymentResult { Errors = new[] { "Refund method not supported" } });
    }
    public Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest voidPaymentRequest)
    {
        return Task.FromResult(new VoidPaymentResult { Errors = new[] { "Void method not supported" } });
    }
    public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest processPaymentRequest)
    {
        return Task.FromResult(new ProcessPaymentResult { Errors = new[] { "Recurring payment not supported" } });
    }
    public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest cancelPaymentRequest)
    {
        return Task.FromResult(new CancelRecurringPaymentResult { Errors = new[] { "Recurring payment not supported" } });
    }
    public Task<bool> CanRePostProcessPaymentAsync(Order order)
    {
        return Task.FromResult(order != null && order.PaymentMethodSystemName == "Payments.PayTabs" &&
            order.PaymentStatus == Nop.Core.Domain.Payments.PaymentStatus.Pending && order.OrderStatus != OrderStatus.Cancelled);
    }
    public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form)
    {
        return Task.FromResult<IList<string>>(new List<string>());
    }
    public Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form)
    {
        return Task.FromResult(new ProcessPaymentRequest());
    }
    public override string GetConfigurationPageUrl()
    {
        return $"{_webHelper.GetStoreLocation()}Admin/PaymentPayTabs/Configure";
    }
    public Type GetPublicViewComponent()
    {
        return typeof(PayTabsViewComponent);
    }
    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new PayTabsSettings());
        await base.InstallAsync();
    }
    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<PayTabsSettings>();
        await base.UninstallAsync();
    }
    public Task<string> GetPaymentMethodDescriptionAsync()
    {
        return Task.FromResult("PayTabs / MEPS - Test card payment (no real charge)");
    }

    #endregion

    #region Properties
    public bool SupportCapture => false;
    public bool SupportPartiallyRefund => false;
    public bool SupportRefund => false;
    public bool SupportVoid => false;
    public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;
    public PaymentMethodType PaymentMethodType => PaymentMethodType.Redirection;
    public bool SkipPaymentInfo => true;

    #endregion
}
