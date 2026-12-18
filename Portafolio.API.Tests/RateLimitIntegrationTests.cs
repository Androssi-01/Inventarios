using System.Net;
using System.Net.Http.Json;
using Portafolio.API.Dtos;

namespace Portafolio.API.Tests;

public class RateLimitIntegrationTests : IClassFixture<ApiFactoryLimiteBajo>
{
    private readonly HttpClient _client;

    public RateLimitIntegrationTests(ApiFactoryLimiteBajo factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Login_Al_Superar_El_Limite_Devuelve_429_Con_RetryAfter()
    {
        var dto = new LoginRequestDto("demo@portafolio.com", "incorrecta");

        for (var i = 0; i < 3; i++)
        {
            var permitido = await _client.PostAsJsonAsync("/api/auth/login", dto);
            Assert.Equal(HttpStatusCode.Unauthorized, permitido.StatusCode);
        }

        var bloqueado = await _client.PostAsJsonAsync("/api/auth/login", dto);

        Assert.Equal(HttpStatusCode.TooManyRequests, bloqueado.StatusCode);
        Assert.True(bloqueado.Headers.Contains("Retry-After"));
    }
}