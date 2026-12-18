using ArumBank.API.Extensions;
using ArumBank.API.Middleware;
using ArumBank.Application.Options;
using ArumBank.Application.Validators;
using ArumBank.Infrastructure;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;

// Bootstrap logger so startup/config-validation failures are still logged
Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ---------- Logging (Serilog: console + rolling JSON file, enriched with CorrelationId) ----------
    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "ArumBank.API"));

    // ---------- Configuration (strongly typed + validated on startup) ----------
    builder.Services.AddArumOptions(builder.Configuration);
    builder.Services.AddArumInfrastructure(builder.Configuration);
    builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

    // ---------- Web / MVC ----------
    builder.Services.AddControllers();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddArumForwardedHeaders();
    builder.Services.AddArumCors(builder.Configuration);
    builder.Services.AddArumRateLimiting();
    builder.Services.AddArumJwtAuthentication(builder.Configuration);
    builder.Services.AddArumSwagger();

    // ---------- Health checks (SQL Server + Redis) ----------
    var sqlConn = builder.Configuration.GetConnectionString("BankingDb")
                  ?? throw new InvalidOperationException("ConnectionStrings:BankingDb is missing.");
    var redisConn = builder.Configuration.GetSection(RedisSettings.SectionName)["ConnectionString"] ?? "localhost:6379";

    builder.Services.AddHealthChecks()
        .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
        .AddSqlServer(sqlConn, name: "sqlserver", tags: ["ready"])
        .AddRedis(redisConn, name: "redis", tags: ["ready"]);

    var app = builder.Build();

    // ---------- HTTP pipeline (order matters) ----------
    app.UseForwardedHeaders();
    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseMiddleware<SecurityHeadersMiddleware>();

    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "ARUM Bank API v1");
            c.DocumentTitle = "ARUM Bank API";
        });
    }

    app.UseCors("Default");
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = h => h.Tags.Contains("live") });
    app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = h => h.Tags.Contains("ready") });

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "ARUM Bank API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
