using ArumBank.Application.DTOs.Lookups;
using ArumBank.Application.Interfaces;
using ArumBank.Domain.Interfaces;
using Dapper;

namespace ArumBank.Infrastructure.Services;

public sealed class LookupService(ISqlConnectionFactory sqlFactory, ICacheService cache) : ILookupService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(15);

    public Task<AllLookupsDto> GetAllAsync(CancellationToken ct = default) =>
        cache.GetOrSetAsync("lookups:all", async token =>
        {
            using var conn = await sqlFactory.CreateOpenConnectionAsync(token);
            const string sql = """
                SELECT AccountTypeId, TypeName, Description, DailyTransactionLimit, MonthlyTransactionLimit,
                       MinInitialDeposit, MaxBalanceLimit, AllowsChequeBook, AllowsLoan
                FROM dbo.AccountType WHERE IsActive = 1 ORDER BY AccountTypeId;

                SELECT ProvinceId, ProvinceName FROM dbo.Province ORDER BY ProvinceId;
                SELECT CityId, ProvinceId, CityName FROM dbo.City ORDER BY ProvinceId, CityName;
                SELECT OccupationId, OccupationName FROM dbo.Occupation ORDER BY OccupationId;
                SELECT IncomeSourceId, SourceName FROM dbo.IncomeSource ORDER BY IncomeSourceId;
                SELECT BusinessCategoryId, CategoryName FROM dbo.BusinessCategory ORDER BY BusinessCategoryId;
                SELECT PurposeId, PurposeName FROM dbo.AccountPurpose ORDER BY PurposeId;
                SELECT PlatformId, PlatformName FROM dbo.FreelancePlatform ORDER BY PlatformId;
                SELECT OperatorId, OperatorName FROM dbo.TelecomOperator WHERE IsActive = 1 ORDER BY OperatorId;
                SELECT CardTypeId, TypeName, DefaultDailySpendLimit, AnnualFee, IsVirtual FROM dbo.CardType ORDER BY CardTypeId;
                SELECT BillerId, BillerName, Category FROM dbo.Biller WHERE IsActive = 1 ORDER BY Category, BillerName;
                SELECT LoanTypeId, TypeName, InterestRate, MinAmount, MaxAmount, MaxTenureMonths FROM dbo.LoanType WHERE IsActive = 1 ORDER BY LoanTypeId;
                SELECT CharityId, CharityName, Category FROM dbo.Charity WHERE IsActive = 1 ORDER BY CharityId;
                SELECT FundId, FundName, RiskLevel, CurrentNAV FROM dbo.MutualFund WHERE IsActive = 1 ORDER BY FundId;
                """;

            using var multi = await conn.QueryMultipleAsync(new CommandDefinition(sql, cancellationToken: token));
            return new AllLookupsDto(
                (await multi.ReadAsync<AccountTypeDto>()).ToList(),
                (await multi.ReadAsync<ProvinceDto>()).ToList(),
                (await multi.ReadAsync<CityDto>()).ToList(),
                (await multi.ReadAsync<OccupationDto>()).ToList(),
                (await multi.ReadAsync<IncomeSourceDto>()).ToList(),
                (await multi.ReadAsync<BusinessCategoryDto>()).ToList(),
                (await multi.ReadAsync<AccountPurposeDto>()).ToList(),
                (await multi.ReadAsync<FreelancePlatformDto>()).ToList(),
                (await multi.ReadAsync<TelecomOperatorDto>()).ToList(),
                (await multi.ReadAsync<CardTypeDto>()).ToList(),
                (await multi.ReadAsync<BillerDto>()).ToList(),
                (await multi.ReadAsync<LoanTypeDto>()).ToList(),
                (await multi.ReadAsync<CharityDto>()).ToList(),
                (await multi.ReadAsync<MutualFundDto>()).ToList());
        }, CacheTtl, ct);

    public Task<IReadOnlyList<AccountTypeDto>> GetAccountTypesAsync(CancellationToken ct = default) =>
        QueryCachedAsync<AccountTypeDto>("lookups:account-types",
            "SELECT AccountTypeId, TypeName, Description, DailyTransactionLimit, MonthlyTransactionLimit, MinInitialDeposit, MaxBalanceLimit, AllowsChequeBook, AllowsLoan FROM dbo.AccountType WHERE IsActive = 1 ORDER BY AccountTypeId", ct);

    public Task<IReadOnlyList<ProvinceDto>> GetProvincesAsync(CancellationToken ct = default) =>
        QueryCachedAsync<ProvinceDto>("lookups:provinces",
            "SELECT ProvinceId, ProvinceName FROM dbo.Province ORDER BY ProvinceId", ct);

    public Task<IReadOnlyList<CityDto>> GetCitiesByProvinceAsync(int provinceId, CancellationToken ct = default) =>
        cache.GetOrSetAsync($"lookups:cities:{provinceId}", async token =>
        {
            using var conn = await sqlFactory.CreateOpenConnectionAsync(token);
            var rows = await conn.QueryAsync<CityDto>(new CommandDefinition(
                "SELECT CityId, ProvinceId, CityName FROM dbo.City WHERE ProvinceId = @ProvinceId ORDER BY CityName",
                new { ProvinceId = provinceId }, cancellationToken: token));
            return (IReadOnlyList<CityDto>)rows.ToList();
        }, CacheTtl, ct);

    public Task<IReadOnlyList<OccupationDto>> GetOccupationsAsync(CancellationToken ct = default) =>
        QueryCachedAsync<OccupationDto>("lookups:occupations",
            "SELECT OccupationId, OccupationName FROM dbo.Occupation ORDER BY OccupationId", ct);

    public Task<IReadOnlyList<IncomeSourceDto>> GetIncomeSourcesAsync(CancellationToken ct = default) =>
        QueryCachedAsync<IncomeSourceDto>("lookups:income-sources",
            "SELECT IncomeSourceId, SourceName FROM dbo.IncomeSource ORDER BY IncomeSourceId", ct);

    public Task<IReadOnlyList<BusinessCategoryDto>> GetBusinessCategoriesAsync(CancellationToken ct = default) =>
        QueryCachedAsync<BusinessCategoryDto>("lookups:business-categories",
            "SELECT BusinessCategoryId, CategoryName FROM dbo.BusinessCategory ORDER BY BusinessCategoryId", ct);

    public Task<IReadOnlyList<AccountPurposeDto>> GetAccountPurposesAsync(CancellationToken ct = default) =>
        QueryCachedAsync<AccountPurposeDto>("lookups:account-purposes",
            "SELECT PurposeId, PurposeName FROM dbo.AccountPurpose ORDER BY PurposeId", ct);

    public Task<IReadOnlyList<FreelancePlatformDto>> GetFreelancePlatformsAsync(CancellationToken ct = default) =>
        QueryCachedAsync<FreelancePlatformDto>("lookups:freelance-platforms",
            "SELECT PlatformId, PlatformName FROM dbo.FreelancePlatform ORDER BY PlatformId", ct);

    public Task<IReadOnlyList<TelecomOperatorDto>> GetTelecomOperatorsAsync(CancellationToken ct = default) =>
        QueryCachedAsync<TelecomOperatorDto>("lookups:telecom-operators",
            "SELECT OperatorId, OperatorName FROM dbo.TelecomOperator WHERE IsActive = 1 ORDER BY OperatorId", ct);

    public Task<IReadOnlyList<CardTypeDto>> GetCardTypesAsync(CancellationToken ct = default) =>
        QueryCachedAsync<CardTypeDto>("lookups:card-types",
            "SELECT CardTypeId, TypeName, DefaultDailySpendLimit, AnnualFee, IsVirtual FROM dbo.CardType ORDER BY CardTypeId", ct);

    public Task<IReadOnlyList<BillerDto>> GetBillersAsync(CancellationToken ct = default) =>
        QueryCachedAsync<BillerDto>("lookups:billers",
            "SELECT BillerId, BillerName, Category FROM dbo.Biller WHERE IsActive = 1 ORDER BY Category, BillerName", ct);

    public Task<IReadOnlyList<LoanTypeDto>> GetLoanTypesAsync(CancellationToken ct = default) =>
        QueryCachedAsync<LoanTypeDto>("lookups:loan-types",
            "SELECT LoanTypeId, TypeName, InterestRate, MinAmount, MaxAmount, MaxTenureMonths FROM dbo.LoanType WHERE IsActive = 1 ORDER BY LoanTypeId", ct);

    public Task<IReadOnlyList<CharityDto>> GetCharitiesAsync(CancellationToken ct = default) =>
        QueryCachedAsync<CharityDto>("lookups:charities",
            "SELECT CharityId, CharityName, Category FROM dbo.Charity WHERE IsActive = 1 ORDER BY CharityId", ct);

    public Task<IReadOnlyList<MutualFundDto>> GetMutualFundsAsync(CancellationToken ct = default) =>
        QueryCachedAsync<MutualFundDto>("lookups:mutual-funds",
            "SELECT FundId, FundName, RiskLevel, CurrentNAV FROM dbo.MutualFund WHERE IsActive = 1 ORDER BY FundId", ct);

    private Task<IReadOnlyList<T>> QueryCachedAsync<T>(string key, string sql, CancellationToken ct) =>
        cache.GetOrSetAsync(key, async token =>
        {
            using var conn = await sqlFactory.CreateOpenConnectionAsync(token);
            var rows = await conn.QueryAsync<T>(new CommandDefinition(sql, cancellationToken: token));
            return (IReadOnlyList<T>)rows.ToList();
        }, CacheTtl, ct);
}
