using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.Interfaces;
using ArumBank.Domain.Enums;
using ArumBank.Domain.Exceptions;
using ArumBank.Domain.Interfaces;
using ArumBank.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace ArumBank.Infrastructure.Services;

public sealed class AsaanProfileProvider(ISqlConnectionFactory sqlFactory) : IDashboardProfileProvider
{
    public AccountTypeKind Kind => AccountTypeKind.AsaanDigital;

    public async Task<BaseAccountProfileDto?> GetProfileAsync(int accountId, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        return await conn.QueryFirstOrDefaultAsync<AsaanAccountProfileDto>(new CommandDefinition(
            "SELECT * FROM dbo.vw_AsaanAccountProfile WHERE AccountId = @AccountId",
            new { AccountId = accountId }, cancellationToken: ct));
    }
}

public sealed class CurrentProfileProvider(ISqlConnectionFactory sqlFactory) : IDashboardProfileProvider
{
    public AccountTypeKind Kind => AccountTypeKind.Current;

    public async Task<BaseAccountProfileDto?> GetProfileAsync(int accountId, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        return await conn.QueryFirstOrDefaultAsync<CurrentAccountProfileDto>(new CommandDefinition(
            "SELECT * FROM dbo.vw_CurrentAccountProfile WHERE AccountId = @AccountId",
            new { AccountId = accountId }, cancellationToken: ct));
    }
}

public sealed class SavingProfileProvider(ISqlConnectionFactory sqlFactory) : IDashboardProfileProvider
{
    public AccountTypeKind Kind => AccountTypeKind.Saving;

    public async Task<BaseAccountProfileDto?> GetProfileAsync(int accountId, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        return await conn.QueryFirstOrDefaultAsync<SavingAccountProfileDto>(new CommandDefinition(
            "SELECT * FROM dbo.vw_SavingAccountProfile WHERE AccountId = @AccountId",
            new { AccountId = accountId }, cancellationToken: ct));
    }
}

public sealed class FreelancerProfileProvider(ISqlConnectionFactory sqlFactory) : IDashboardProfileProvider
{
    public AccountTypeKind Kind => AccountTypeKind.FreelancerDigital;

    public async Task<BaseAccountProfileDto?> GetProfileAsync(int accountId, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        return await conn.QueryFirstOrDefaultAsync<FreelancerAccountProfileDto>(new CommandDefinition(
            "SELECT * FROM dbo.vw_FreelancerAccountProfile WHERE AccountId = @AccountId",
            new { AccountId = accountId }, cancellationToken: ct));
    }
}

public sealed class DashboardProfileProviderFactory(IEnumerable<IDashboardProfileProvider> providers)
    : IDashboardProfileProviderFactory
{
    private readonly Dictionary<AccountTypeKind, IDashboardProfileProvider> _map =
        providers.ToDictionary(p => p.Kind);

    public IDashboardProfileProvider Resolve(string accountTypeName)
    {
        if (!AccountTypeNames.TryParse(accountTypeName, out var kind) || !_map.TryGetValue(kind, out var provider))
            throw new BusinessRuleException($"Unsupported account type '{accountTypeName}'.");
        return provider;
    }
}

public sealed class ProfileService(
    BankingDbContext db,
    ISqlConnectionFactory sqlFactory,
    IDashboardProfileProviderFactory providerFactory) : IProfileService
{
    public async Task<CustomerDashboardDto> GetDashboardAsync(int customerId, int accountId, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var dto = await conn.QueryFirstOrDefaultAsync<CustomerDashboardDto>(new CommandDefinition(
            "SELECT * FROM dbo.vw_CustomerDashboard WHERE CustomerId = @CustomerId AND AccountId = @AccountId",
            new { CustomerId = customerId, AccountId = accountId }, cancellationToken: ct));

        return dto ?? throw new NotFoundException("Active account dashboard not found.");
    }

    public async Task<BaseAccountProfileDto> GetProfileAsync(int accountId, string accountTypeName, CancellationToken ct = default)
    {
        var provider = providerFactory.Resolve(accountTypeName);
        var profile = await provider.GetProfileAsync(accountId, ct)
                      ?? throw new NotFoundException("Account profile not found.");

        var rowVer = await db.Accounts.AsNoTracking()
            .Where(a => a.AccountId == accountId)
            .Select(a => a.RowVer)
            .FirstOrDefaultAsync(ct);

        profile.RowVerBase64 = rowVer is { Length: > 0 } ? Convert.ToBase64String(rowVer) : string.Empty;
        return profile;
    }

    public async Task UpdateContactAsync(int customerId, int accountId, UpdateContactRequest request, CancellationToken ct = default)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException("Customer not found.");

        // Optimistic concurrency check using Account.RowVer when supplied
        if (!string.IsNullOrWhiteSpace(request.RowVerBase64))
        {
            byte[] expected;
            try { expected = Convert.FromBase64String(request.RowVerBase64); }
            catch (FormatException) { throw new BusinessRuleException("Invalid RowVerBase64 format."); }

            var account = await db.Accounts.FirstOrDefaultAsync(a => a.AccountId == accountId && a.CustomerId == customerId, ct)
                ?? throw new NotFoundException("Account not found.");

            if (!account.RowVer.SequenceEqual(expected))
                throw new DbUpdateConcurrencyException("Account RowVer mismatch.");
        }

        customer.UpdateContact(request.MobileNumber, request.Email);
        await db.SaveChangesAsync(ct);
    }
}
