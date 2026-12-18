using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ArumBank.Application.Interfaces;
using ArumBank.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace ArumBank.API.Security;

public static class PolicyNames
{
    public const string RequireCurrentAccount = "RequireCurrentAccount";
    public const string RequireSavingAccount = "RequireSavingAccount";
    public const string RequireFreelancerAccount = "RequireFreelancerAccount";
    public const string RequireAsaanAccount = "RequireAsaanAccount";
    public const string CanRequestLoan = "CanRequestLoan";
    public const string CanRequestChequeBook = "CanRequestChequeBook";
}

public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public int CustomerId =>
        int.TryParse(User?.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new UnauthorizedAccessException("Missing CustomerId claim.");

    public int AccountId =>
        int.TryParse(User?.FindFirstValue("accountId"), out var id)
            ? id
            : throw new UnauthorizedAccessException("Missing accountId claim.");

    public string Username => User?.FindFirstValue("username") ?? string.Empty;
    public string AccountType => User?.FindFirstValue("accountType") ?? string.Empty;
    public string? JwtId => User?.FindFirstValue(JwtRegisteredClaimNames.Jti);
    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => accessor.HttpContext?.Request.Headers.UserAgent.ToString();
}

/// <summary>ABAC requirement verifying that the caller owns the target CustomerId or AccountId resource.</summary>
public sealed class ResourceOwnershipRequirement : IAuthorizationRequirement;

public sealed class OwnershipAuthorizationHandler : AuthorizationHandler<ResourceOwnershipRequirement, int>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ResourceOwnershipRequirement requirement,
        int targetCustomerId)
    {
        var sub = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(sub, out var callerId) && callerId == targetCustomerId)
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}

public static class AuthorizationExtensions
{
    public static IServiceCollection AddArumAuthorization(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IAuthorizationHandler, OwnershipAuthorizationHandler>();

        services.AddAuthorizationBuilder()
            .AddPolicy(PolicyNames.RequireCurrentAccount, p => p.RequireClaim("accountType", AccountTypeNames.Current))
            .AddPolicy(PolicyNames.RequireSavingAccount, p => p.RequireClaim("accountType", AccountTypeNames.Saving))
            .AddPolicy(PolicyNames.RequireFreelancerAccount, p => p.RequireClaim("accountType", AccountTypeNames.FreelancerDigital))
            .AddPolicy(PolicyNames.RequireAsaanAccount, p => p.RequireClaim("accountType", AccountTypeNames.AsaanDigital))
            .AddPolicy(PolicyNames.CanRequestLoan, p => p.RequireAssertion(ctx =>
                ctx.User.HasClaim(c => c.Type == "accountType" && c.Value != AccountTypeNames.AsaanDigital)))
            .AddPolicy(PolicyNames.CanRequestChequeBook, p => p.RequireAssertion(ctx =>
                ctx.User.HasClaim(c => c.Type == "accountType" && c.Value != AccountTypeNames.AsaanDigital)));

        return services;
    }
}
