using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using StoreServer.models;
using StoreServer.Repositories;
using StoreServer.Services;
namespace StoreServer.Security;

public static class SecurityRegistration
{
    public static void AddStoreSecurity(this IServiceCollection services, IConfiguration config)
    {
        var key = config["Jwt:Key"] ?? throw new InvalidOperationException("Настройте секрет Jwt:Key через user-secrets или переменную Jwt__Key.");
        if (Encoding.UTF8.GetByteCount(key) < 32)
            throw new InvalidOperationException("Ключ JWT должен содержать минимум 32 байта.");
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthorizationHandler, OwnerHandler>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.TokenValidationParameters = new()
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = config["Jwt:Issuer"],
                ValidAudience = config["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                NameClaimType = "name",
                RoleClaimType = "role",
                ClockSkew = TimeSpan.Zero,
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }
            };
            o.Events = new JwtBearerEvents
            {
                OnTokenValidated = async ctx =>
                {
                    var repository = ctx.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                    if (!int.TryParse(ctx.Principal?.FindFirst("sub")?.Value, out var id))
                    {
                        ctx.Fail("Некорректный пользователь");
                        return;
                    }
                    var user = await repository.GetByIdAsync(id, ctx.HttpContext.RequestAborted);
                    if (user == null || !user.IsActive || user.Role.RoleName != ctx.Principal?.FindFirst("role")?.Value)
                        ctx.Fail("Учётная запись или роль изменены");
                },
                OnChallenge = async ctx =>
                {
                    ctx.HandleResponse();
                    ctx.Response.StatusCode = 401;
                    ctx.Response.Headers.WWWAuthenticate = "Bearer";
                    await ctx.Response.WriteAsJsonAsync(new
                    {
                        error = "Требуется вход: токен отсутствует, недействителен или истёк."
                    });
                },
                OnForbidden = ctx =>
                {
                    ctx.Response.StatusCode = 403;
                    return ctx.Response.WriteAsJsonAsync(new
                    {
                        error = "Недостаточно прав для этого действия."
                    });
                }
            };
        });
        services.AddAuthorization(o =>
        {
            o.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
            o.AddPolicy("ManageProducts", p => p.RequireRole("Admin", "Operator"));
            o.AddPolicy("Profiles", p => p.RequireRole("Admin", "User"));
            o.AddPolicy("OwnResource", p => p.RequireAuthenticatedUser().AddRequirements(new OwnerRequirement()));
        });
        var origins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
        services.AddCors(o => o.AddPolicy("Frontend", p => p
            .WithOrigins(origins)
            .WithHeaders("Authorization", "Content-Type")
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
            .WithExposedHeaders("X-Total-Count", "Retry-After")));
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = 429;
            o.AddPolicy("Login", ctx => RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = config.GetValue<int>("RateLimiting:LoginPermitLimit", 5),
                    Window = TimeSpan.FromSeconds(config.GetValue<int>("RateLimiting:LoginWindowSeconds", 60)),
                    QueueLimit = 0
                }));
            o.OnRejected = async (ctx, ct) =>
            {
                ctx.HttpContext.Response.Headers.RetryAfter = config.GetValue<int>("RateLimiting:LoginWindowSeconds", 60).ToString();
                await ctx.HttpContext.Response.WriteAsJsonAsync(new
                {
                    error = "Слишком много попыток входа. Подождите и повторите."
                }, ct);
            };
        });
    }
}
