namespace ArumBank.Application.DTOs.Lookups;

public sealed record AccountTypeDto(
    int AccountTypeId,
    string TypeName,
    string? Description,
    decimal DailyTransactionLimit,
    decimal MonthlyTransactionLimit,
    decimal MinInitialDeposit,
    decimal? MaxBalanceLimit,
    bool AllowsChequeBook,
    bool AllowsLoan);

public sealed record ProvinceDto(int ProvinceId, string ProvinceName);
public sealed record CityDto(int CityId, int ProvinceId, string CityName);
public sealed record OccupationDto(int OccupationId, string OccupationName);
public sealed record IncomeSourceDto(int IncomeSourceId, string SourceName);
public sealed record BusinessCategoryDto(int BusinessCategoryId, string CategoryName);
public sealed record AccountPurposeDto(int PurposeId, string PurposeName);
public sealed record FreelancePlatformDto(int PlatformId, string PlatformName);
public sealed record TelecomOperatorDto(int OperatorId, string OperatorName);
public sealed record CardTypeDto(int CardTypeId, string TypeName, decimal DefaultDailySpendLimit, decimal AnnualFee, bool IsVirtual);
public sealed record BillerDto(int BillerId, string BillerName, string Category);
public sealed record LoanTypeDto(int LoanTypeId, string TypeName, decimal InterestRate, decimal MinAmount, decimal MaxAmount, int MaxTenureMonths);
public sealed record CharityDto(int CharityId, string CharityName, string Category);
public sealed record MutualFundDto(int FundId, string FundName, string RiskLevel, decimal CurrentNAV);

public sealed record AllLookupsDto(
    IReadOnlyList<AccountTypeDto> AccountTypes,
    IReadOnlyList<ProvinceDto> Provinces,
    IReadOnlyList<CityDto> Cities,
    IReadOnlyList<OccupationDto> Occupations,
    IReadOnlyList<IncomeSourceDto> IncomeSources,
    IReadOnlyList<BusinessCategoryDto> BusinessCategories,
    IReadOnlyList<AccountPurposeDto> AccountPurposes,
    IReadOnlyList<FreelancePlatformDto> FreelancePlatforms,
    IReadOnlyList<TelecomOperatorDto> TelecomOperators,
    IReadOnlyList<CardTypeDto> CardTypes,
    IReadOnlyList<BillerDto> Billers,
    IReadOnlyList<LoanTypeDto> LoanTypes,
    IReadOnlyList<CharityDto> Charities,
    IReadOnlyList<MutualFundDto> MutualFunds);
