using Microsoft.AspNetCore.Hosting;

namespace Portafolio.API.Tests;

public class ApiFactoryLimiteBajo : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("RateLimit:Login:Permit", "3");
    }
}