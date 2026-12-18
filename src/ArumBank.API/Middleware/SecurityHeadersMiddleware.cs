namespace ArumBank.API.Middleware;

/// <summary>Adds hardening headers to every response.</summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next, IWebHostEnvironment env)
{
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var h = context.Response.Headers;
            h["X-Content-Type-Options"] = "nosniff";
            h["X-Frame-Options"] = "DENY";
            h["Referrer-Policy"] = "no-referrer";
            h["Permissions-Policy"] = "geolocation=(), camera=(), microphone=()";

            // Swagger UI needs inline scripts/styles, so the API-only CSP is relaxed just for /swagger in Development.
            var isSwagger = env.IsDevelopment() && context.Request.Path.StartsWithSegments("/swagger");
            h["Content-Security-Policy"] = isSwagger
                ? "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; script-src 'self' 'unsafe-inline'"
                : "default-src 'none'; frame-ancestors 'none'";
            return Task.CompletedTask;
        });
        return next(context);
    }
}
