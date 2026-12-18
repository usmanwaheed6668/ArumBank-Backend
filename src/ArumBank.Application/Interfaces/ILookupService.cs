using ArumBank.Application.DTOs.Lookups;

namespace ArumBank.Application.Interfaces;

public interface ILookupService
{
    Task<AllLookupsDto> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AccountTypeDto>> GetAccountTypesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProvinceDto>> GetProvincesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CityDto>> GetCitiesByProvinceAsync(int provinceId, CancellationToken ct = default);
    Task<IReadOnlyList<OccupationDto>> GetOccupationsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<IncomeSourceDto>> GetIncomeSourcesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<BusinessCategoryDto>> GetBusinessCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AccountPurposeDto>> GetAccountPurposesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<FreelancePlatformDto>> GetFreelancePlatformsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TelecomOperatorDto>> GetTelecomOperatorsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CardTypeDto>> GetCardTypesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<BillerDto>> GetBillersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<LoanTypeDto>> GetLoanTypesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CharityDto>> GetCharitiesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MutualFundDto>> GetMutualFundsAsync(CancellationToken ct = default);
}
