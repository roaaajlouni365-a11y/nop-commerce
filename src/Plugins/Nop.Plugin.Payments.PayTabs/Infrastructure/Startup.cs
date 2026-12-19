using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
namespace Nop.Plugin.Payments.PayTabs.Infrastructure;
public class Startup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration) => services.AddScoped<Gateway>();
    public void Configure(IApplicationBuilder application) { }
    public int Order => 3000;
}
