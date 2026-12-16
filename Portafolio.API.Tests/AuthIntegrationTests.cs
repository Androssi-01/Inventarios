using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Portafolio.API.Dtos;

namespace Portafolio.API.Tests;

public class AuthIntegrationTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public AuthIntegrationTests(ApiFactory factory) => _client = factory.CreateClient();

    private async Task<string> LoginAsync(string email, string password)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(email, password));
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        return body!.Token;
    }

    private HttpRequestMessage Pedir(HttpMethod metodo, string url, string? token, object? cuerpo = null)
    {
        var req = new HttpRequestMessage(metodo, url);
        if (token is not null)
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (cuerpo is not null)
            req.Content = JsonContent.Create(cuerpo);
        return req;
    }

    [Fact]
    public async Task Login_Demo_Devuelve_Token_Con_Rol_Demo()
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto("demo@portafolio.com", "Demo123!"));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.Equal("Demo", body!.Rol);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
    }

    [Fact]
    public async Task Login_Admin_Devuelve_Rol_Admin()
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto("admin@test.com", "Admin-Test-123!"));

        var body = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.Equal("Admin", body!.Rol);
    }

    [Fact]
    public async Task Login_Con_Contrasena_Mala_Devuelve_401()
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequestDto("demo@portafolio.com", "incorrecta"));

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Theory]
    [InlineData("/api/clientes")]
    [InlineData("/api/productos")]
    [InlineData("/api/proveedores")]
    public async Task Lectura_Sin_Token_Devuelve_401(string url)
    {
        var resp = await _client.SendAsync(Pedir(HttpMethod.Get, url, null));
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Token_Manipulado_Devuelve_401()
    {
        var resp = await _client.SendAsync(Pedir(HttpMethod.Get, "/api/clientes", "token.falso.firma"));
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/clientes")]
    [InlineData("PUT", "/api/clientes/1")]
    [InlineData("DELETE", "/api/clientes/1")]
    [InlineData("POST", "/api/productos")]
    [InlineData("DELETE", "/api/productos/1")]
    [InlineData("POST", "/api/proveedores")]
    [InlineData("DELETE", "/api/proveedores/1")]
    public async Task Escritura_Con_Rol_Demo_Devuelve_403(string metodo, string url)
    {
        var token = await LoginAsync("demo@portafolio.com", "Demo123!");

        var resp = await _client.SendAsync(Pedir(new HttpMethod(metodo), url, token, new { }));

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Health_Live_Responde_Sin_Token()
    {
        var resp = await _client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }
}