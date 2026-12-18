using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using FluentValidation;
using Portafolio.API.Services;
using Portafolio.API.Data;
using Portafolio.API.Validators;
using Portafolio.API.Endpoints;
using Portafolio.API.Middlewares;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;




var builder = WebApplication.CreateBuilder(args);

// 1. Configuración de CORS
// Busca esta parte y reemplázala:
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        // Leemos los orígenes permitidos desde una variable de entorno, 
        // o usamos "*" (cualquiera) si estamos en desarrollo local.
        var allowedOrigins = builder.Configuration["Cors:AllowedOrigins"]
            ?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            ?? new[] { "*" };

        if (allowedOrigins.Contains("*"))
        {
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
        }
        else
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
    });
});

builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;

    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Ingresa el token JWT obtenido del login."
        };

        var securityRequirement = new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
        };

        if (document.Paths != null)
        {
            foreach (var (pathKey, path) in document.Paths)
            {
                if (path.Operations == null || pathKey.Contains("/auth/login")) continue;
                foreach (var operation in path.Operations.Values)
                {
                    operation.Security ??= new List<OpenApiSecurityRequirement>();
                    operation.Security.Add(securityRequirement);
                }
            }
        }

        return Task.CompletedTask;
    });
});

builder.Services.AddValidatorsFromAssemblyContaining<ClienteCreateValidator>();
builder.Services.AddDbContext<PortafolioDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(15),
            errorNumbersToAdd: null)));


builder.Services.AddSingleton<JwtTokenService>();

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException("Jwt:Key no está configurada o es demasiado corta.");


builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)

    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Portafolio.Auth");

                logger.LogWarning(
                    "Autenticación JWT fallida en {Path}: {Motivo}",
                    context.Request.Path,
                    context.Exception.GetType().Name);

                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Portafolio.Auth");

                logger.LogDebug(
                    "Token válido para {Usuario}",
                    context.Principal?.Identity?.Name ?? "desconocido");

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Escritura: solo Admin
    options.AddPolicy("SoloAdmin", policy => policy.RequireRole("Admin"));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Un contador por IP. Los valores se leen de configuración en cada partición nueva.
    options.AddPolicy("login", httpContext =>
    {
        var config = httpContext.RequestServices.GetRequiredService<IConfiguration>();
        var permitidos = config.GetValue("RateLimit:Login:Permit", 5);
        var ventanaSeg = config.GetValue("RateLimit:Login:WindowSeconds", 60);
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconocida";

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitidos,
            Window = TimeSpan.FromSeconds(ventanaSeg),
            QueueLimit = 0
        });
    });

    options.OnRejected = async (context, ct) =>
    {
        var http = context.HttpContext;
        var config = http.RequestServices.GetRequiredService<IConfiguration>();
        var espera = config.GetValue("RateLimit:Login:WindowSeconds", 60);

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            espera = (int)Math.Ceiling(retryAfter.TotalSeconds);

        http.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("Portafolio.Auth")
            .LogWarning("Límite de intentos de login excedido desde {Ip}", http.Connection.RemoteIpAddress);

        http.Response.Headers.RetryAfter = espera.ToString();
        await http.Response.WriteAsJsonAsync(new
        {
            status = 429,
            title = "Demasiadas solicitudes",
            detail = $"Demasiados intentos de inicio de sesión. Intenta de nuevo en {espera} segundos."
        }, ct);
    };
});

builder.Services.AddHealthChecks()
    .AddDbContextCheck<PortafolioDbContext>("base-de-datos");

var app = builder.Build();



app.UseMiddleware<ExceptionMiddleware>();
app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapOpenApi();
// 5. Mapeo de Endpoints (¡La magia de la limpieza!)
app.MapAuthEndpoints();
app.MapClientesEndpoints();
app.MapProductosEndpoints();
app.MapProveedoresEndpoints();
app.MapProductosProveedoresEndpoints();

app.Run();

public partial class Program { }