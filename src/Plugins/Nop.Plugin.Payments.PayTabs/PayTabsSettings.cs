using Nop.Core.Configuration;
namespace Nop.Plugin.Payments.PayTabs;
public class PayTabsSettings : ISettings
{
    public int ProfileId { get; set; } = 190661;
    public string EncryptedServerKey { get; set; } = "";
    public string PublicBaseUrl { get; set; } = "";
    public bool Enabled { get; set; }
}
