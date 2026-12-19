using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Common;
using Nop.Services.Helpers;
using Nop.Services.Directory;
using Nop.Services.Orders;
using Nop.Services.Security;

namespace Nop.Plugin.Payments.PayTabs;

public class Gateway(PayTabsSettings settings, IEncryptionService encryption,
    IOrderService orders, IOrderProcessingService processing, IAddressService addresses,
    ICountryService countries, IWebHelper web)
{
    public const string Endpoint = "https://secure-jordan.paytabs.com";
    // Serialize confirmations in this single-store process. Replays must not repeat order side effects.
    private static readonly SemaphoreSlim ConfirmationLock = new(1, 1);
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(35) };
    public string Key => string.IsNullOrEmpty(settings.EncryptedServerKey) ? "" : encryption.DecryptText(settings.EncryptedServerKey);
    public string BaseUrl => string.IsNullOrWhiteSpace(settings.PublicBaseUrl)
        ? web.GetStoreLocation().TrimEnd('/') : settings.PublicBaseUrl.TrimEnd('/');

    private async Task<JsonObject> SendAsync(string path, object payload)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint + path);
        request.Headers.Add("authorization", Key);
        request.Content = JsonContent.Create(payload);
        using var response = await Client.SendAsync(request);
        // Do not log raw responses, credentials, customer details or card information.
        var result = JsonNode.Parse(await response.Content.ReadAsStringAsync()) as JsonObject;
        if (!response.IsSuccessStatusCode || result is null || result.ContainsKey("code"))
        {
            var code = result?["code"]?.ToString() ?? ((int)response.StatusCode).ToString();
            // Report only the provider's short error, with credentials redacted; never the full payload.
            var detail = result?["message"]?.ToString() ?? "No error details returned.";
            if (!string.IsNullOrEmpty(Key)) detail = detail.Replace(Key, "[redacted]", StringComparison.Ordinal);
            detail = System.Text.RegularExpressions.Regex.Replace(detail, @"[\r\n\t]", " ");
            if (detail.Length > 240) detail = detail[..240];
            throw new InvalidOperationException($"PayTabs error {code}: {detail} Your order remains unpaid; retry payment from My account > Orders after correcting the issue.");
        }
        return result;
    }

    public static decimal Amount(Order order) => decimal.Round(order.OrderTotal * order.CurrencyRate, 3, MidpointRounding.AwayFromZero);
    public static string CartId(Order order) => $"TICK-{order.OrderGuid:D}";
    public static string Str(JsonObject json, string property) => json[property]?.ToString() ?? "";

    public async Task<string> StartAsync(Order order)
    {
        if (!settings.Enabled || settings.ProfileId <= 0 || string.IsNullOrWhiteSpace(Key))
            throw new InvalidOperationException("PayTabs is not configured.");
        if (order.Deleted || order.PaymentMethodSystemName != "Payments.PayTabs" || order.OrderStatus == OrderStatus.Cancelled || order.PaymentStatus != PaymentStatus.Pending)
            throw new InvalidOperationException("This order cannot be paid through PayTabs.");
        var address = await addresses.GetAddressByIdAsync(order.BillingAddressId);
        var country = address.CountryId.HasValue ? await countries.GetCountryByIdAsync(address.CountryId.Value) : null;
        var payload = new Dictionary<string, object>
        {
            ["profile_id"] = settings.ProfileId, ["tran_type"] = "sale", ["tran_class"] = "ecom",
            ["cart_id"] = CartId(order), ["cart_currency"] = order.CustomerCurrencyCode,
            ["cart_amount"] = Amount(order), ["cart_description"] = $"TICK order {order.CustomOrderNumber}",
            ["return"] = BaseUrl + "/Plugins/PayTabs/Return",
            ["customer_details"] = new { name = $"{address.FirstName} {address.LastName}", email = address.Email,
                phone = address.PhoneNumber, street1 = address.Address1, city = address.City,
                country = country?.TwoLetterIsoCode, zip = address.ZipPostalCode },
            ["hide_shipping"] = true
        };
        if (Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri) && uri.Scheme == "https" && !uri.IsLoopback)
            payload["callback"] = BaseUrl + "/Plugins/PayTabs/Callback";
        var response = await SendAsync("/payment/request", payload);
        var reference = Str(response, "tran_ref");
        // This integration is intentionally test-only. Do not redirect to a live transaction.
        if (!reference.StartsWith("TST", StringComparison.Ordinal))
            throw new InvalidOperationException("TICK accepts a PayTabs Test Profile only. Select the Test profile in PayTabs.");
        if (!Uri.TryCreate(Str(response, "redirect_url"), UriKind.Absolute, out var redirect) ||
            redirect.Scheme != "https" || !redirect.Host.Equals("secure-jordan.paytabs.com", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("PayTabs returned an unexpected payment page address.");
        return redirect.AbsoluteUri;
    }

    public static bool ValidSignature(string payload, string signature, string key)
    {
        if (string.IsNullOrWhiteSpace(key) || signature.Length != 64) return false;
        try
        {
            return CryptographicOperations.FixedTimeEquals(
                HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(payload)), Convert.FromHexString(signature));
        }
        catch (FormatException) { return false; }
    }

    public static bool Matches(Order order, JsonObject transaction)
    {
        return Str(transaction, "cart_id") == CartId(order) &&
            Str(transaction, "tran_ref").StartsWith("TST", StringComparison.Ordinal) &&
            Str(transaction, "tran_type").Equals("Sale", StringComparison.OrdinalIgnoreCase) &&
            Str(transaction, "cart_currency").Equals(order.CustomerCurrencyCode, StringComparison.OrdinalIgnoreCase) &&
            decimal.TryParse(Str(transaction, "cart_amount"), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) && amount == Amount(order);
    }

    // The browser return is only a hint. Query PayTabs server-to-server before changing an order.
    public async Task<Order> ConfirmAsync(string reference)
    {
        if (!settings.Enabled || reference.Length > 100 || !reference.StartsWith("TST", StringComparison.Ordinal)) return null;
        var transaction = await SendAsync("/payment/query", new { profile_id = settings.ProfileId, tran_ref = reference });
        if (Str(transaction, "tran_ref") != reference) return null;
        var cart = Str(transaction, "cart_id");
        if (!cart.StartsWith("TICK-", StringComparison.Ordinal) || !Guid.TryParse(cart[5..], out var guid)) return null;
        await ConfirmationLock.WaitAsync();
        try
        {
            var order = await orders.GetOrderByGuidAsync(guid);
            if (order is null || order.Deleted || order.PaymentMethodSystemName != "Payments.PayTabs" ||
                order.OrderStatus == OrderStatus.Cancelled || !Matches(order, transaction)) return null;
            if (transaction["payment_result"]?["response_status"]?.ToString() == "A" && processing.CanMarkOrderAsPaid(order))
            {
                order.AuthorizationTransactionId = reference;
                order.CaptureTransactionId = reference;
                await orders.UpdateOrderAsync(order);
                await processing.MarkOrderAsPaidAsync(order);
            }
            return order;
        }
        finally { ConfirmationLock.Release(); }
    }
}
