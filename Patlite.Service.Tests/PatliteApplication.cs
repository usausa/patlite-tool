namespace Patlite.Service;

using System.Globalization;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

internal sealed class PatliteApplication : WebApplicationFactory<Program>
{
    private readonly int port;

    public PatliteApplication(int port)
    {
        this.port = port;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("Patlite:Host", "127.0.0.1");
        builder.UseSetting("Patlite:Port", port.ToString(CultureInfo.InvariantCulture));
    }
}
