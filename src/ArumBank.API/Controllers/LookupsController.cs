using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ArumBank.API.Extensions;
using ArumBank.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;

namespace ArumBank.API.Controllers;

[ApiController]
[Route("api/v1/lookups")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicies.General)]
public sealed class LookupsController(ILookupService lookups) : ControllerBase
{
    [HttpGet("all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    public Task<IActionResult> GetAll(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetAllAsync(ct));

    [HttpGet("account-types")]
    public Task<IActionResult> GetAccountTypes(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetAccountTypesAsync(ct));

    [HttpGet("provinces")]
    public Task<IActionResult> GetProvinces(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetProvincesAsync(ct));

    [HttpGet("cities/{provinceId:int}")]
    public Task<IActionResult> GetCities(int provinceId, CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetCitiesByProvinceAsync(provinceId, ct));

    [HttpGet("occupations")]
    public Task<IActionResult> GetOccupations(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetOccupationsAsync(ct));

    [HttpGet("income-sources")]
    public Task<IActionResult> GetIncomeSources(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetIncomeSourcesAsync(ct));

    [HttpGet("business-categories")]
    public Task<IActionResult> GetBusinessCategories(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetBusinessCategoriesAsync(ct));

    [HttpGet("account-purposes")]
    public Task<IActionResult> GetAccountPurposes(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetAccountPurposesAsync(ct));

    [HttpGet("freelance-platforms")]
    public Task<IActionResult> GetFreelancePlatforms(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetFreelancePlatformsAsync(ct));

    [HttpGet("telecom-operators")]
    public Task<IActionResult> GetTelecomOperators(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetTelecomOperatorsAsync(ct));

    [HttpGet("card-types")]
    public Task<IActionResult> GetCardTypes(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetCardTypesAsync(ct));

    [HttpGet("billers")]
    public Task<IActionResult> GetBillers(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetBillersAsync(ct));

    [HttpGet("loan-types")]
    public Task<IActionResult> GetLoanTypes(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetLoanTypesAsync(ct));

    [HttpGet("charities")]
    public Task<IActionResult> GetCharities(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetCharitiesAsync(ct));

    [HttpGet("mutual-funds")]
    public Task<IActionResult> GetMutualFunds(CancellationToken ct) =>
        CachedOkAsync(() => lookups.GetMutualFundsAsync(ct));

    /// <summary>Honors REST Cacheable constraint via Cache-Control + weak ETag / 304 Not Modified.</summary>
    private async Task<IActionResult> CachedOkAsync<T>(Func<Task<T>> loader)
    {
        var data = await loader();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(data);
        var etag = $"W/\"{Convert.ToHexString(SHA256.HashData(bytes))[..16]}\"";

        Response.Headers[HeaderNames.CacheControl] = "public, max-age=900";
        Response.Headers[HeaderNames.ETag] = etag;

        if (Request.Headers.IfNoneMatch.Any(v => string.Equals(v, etag, StringComparison.Ordinal)))
            return StatusCode(StatusCodes.Status304NotModified);

        return Ok(data);
    }
}
