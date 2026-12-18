using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Portafolio.API.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private static readonly Dictionary<string, string> Ajustes = new()
    {
        ["Jwt:Key"] = "clave-de-integracion-con-mas-de-32-caracteres-123",
        ["Jwt:Issuer"] = "PortafolioAPI",
        ["Jwt:Audience"] = "PortafolioReact",
        ["Admin:Email"] = "admin@test.com",
        ["Admin:Password"] = "Admin-Test-123!",
        ["ConnectionStrings:DefaultConnection"] =
            "Server=localhost,1;Database=NoExiste;User Id=x;Password=x;TrustServerCertificate=True;Connect Timeout=1",
        ["RateLimit:Login:Permit"] = "1000",
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        foreach (var (clave, valor) in Ajustes)
            builder.UseSetting(clave, valor);
    }
}