using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using ArumBank.API.Security;
using ArumBank.Application.Options;
using ArumBank.Domain.Interfaces;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace ArumBank.API.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>Binds an options class and validates it on startup (fail fast, never hardcode secrets).</summary>
    public static IServiceCollection AddValidatedOptions<T>(this IServiceCollection services, IConfiguration config, string section)
        where T : class
    {
        services.AddOptions<T>()
                .Bind(config.GetSection(section))
                .ValidateDataAnnotations()
                .ValidateOnStart();
        return services;
    }

    public static IServiceCollection AddArumOptions(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatedOptions<JwtSettings>(config, JwtSettings.SectionName);
        services.AddValidatedOptions<SupabaseSettings>(config, SupabaseSettings.SectionName);
        services.AddValidatedOptions<RedisSettings>(config, RedisSettings.SectionName);
        services.AddValidatedOptions<EmailSettings>(config, EmailSettings.SectionName);
        services.AddValidatedOptions<OtpSettings>(config, OtpSettings.SectionName);
        services.AddValidatedOptions<CorsSettings>(config, CorsSettings.SectionName);
        services.AddValidatedOptions<DatabaseSettings>(config, DatabaseSettings.SectionName);
        return services;
    }

    public static IServiceCollection AddArumJwtAuthentication(this IServiceCollection services, IConfiguration config)
    {
        var jwt = config.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false; // keep "sub", "jti" as-is
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "username",
                    RoleClaimType = "role"
                };
                o.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async ctx =>
                    {
                        var jti = ctx.Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);
                        if (!string.IsNullOrEmpty(jti))
                        {
                            var cache = ctx.HttpContext.RequestServices.GetRequiredService<ICacheService>();
                            var blacklisted = await cache.GetStringAsync($"jwt:blacklist:{jti}", ctx.HttpContext.RequestAborted);
                            if (blacklisted is not null)
                                ctx.Fail("Token has been revoked.");
                        }
                    }
                };
            });

        services.AddArumAuthorization();
        return services;
    }

    public static IServiceCollection AddArumCors(this IServiceCollection services, IConfiguration config)
    {
        var cors = config.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();
        services.AddCors(o => o.AddPolicy("Default", p => p
            .WithOrigins(cors.AllowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("X-Correlation-ID", "ETag", "Retry-After", "Content-Disposition")));
        return services;
    }

    /// <summary>Makes the API correct behind a reverse proxy / load balancer (real client IP + original scheme).</summary>
    public static IServiceCollection AddArumForwardedHeaders(this IServiceCollection services)
    {
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            // Trust the proxies of your own infrastructure; clear defaults so a configured proxy network can be added.
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
            o.KnownProxies.Add(IPAddress.Loopback);
            o.KnownProxies.Add(IPAddress.IPv6Loopback);
        });
        return services;
    }

    public static IServiceCollection AddArumSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "ARUM Bank API",
                Version = "v1",
                Description = "Enterprise banking backend. Authorize with `Bearer {accessToken}`. " +
                              "Money-moving POSTs require an `Idempotency-Key` header (GUID)."
            });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Paste only the JWT access token."
            });

            c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });
        return services;
    }
}
