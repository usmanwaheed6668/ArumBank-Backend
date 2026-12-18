using ArumBank.API.Extensions;
using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArumBank.API.Controllers;

[ApiController]
[Route("api/v1/bills")]
[Authorize]
public sealed class BillsController(IPaymentsService payments) : ControllerBase
{
    [HttpGet("unpaid")]
    [EnableRateLimiting(RateLimitPolicies.General)]
    public async Task<ActionResult<IReadOnlyList<BillDto>>> GetUnpaid([FromQuery] string? consumerNumber, [FromQuery] int? billerId, CancellationToken ct) =>
        Ok(await payments.GetUnpaidBillsAsync(consumerNumber, billerId, ct));

    [HttpPost("pay")]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    public async Task<ActionResult<OperationResultDto>> Pay([FromBody] PayBillRequest request, [FromServices] ICurrentUserService user, CancellationToken ct) =>
        Ok(await payments.PayBillAsync(user.AccountId, request, IdempotencyHeaderHelper.ParseRequiredKey(Request), ct));
}

[ApiController]
[Route("api/v1/topups")]
[Authorize]
public sealed class TopUpsController(IPaymentsService payments, ICurrentUserService user) : ControllerBase
{
    [HttpGet]
    [EnableRateLimiting(RateLimitPolicies.General)]
    public async Task<ActionResult<PagedResult<MobileTopUpDto>>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Ok(await payments.GetTopUpsAsync(user.AccountId, page, pageSize, ct));

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    public async Task<ActionResult<OperationResultDto>> TopUp([FromBody] MobileTopUpRequest request, CancellationToken ct) =>
        Ok(await payments.TopUpAsync(user.AccountId, request, IdempotencyHeaderHelper.ParseRequiredKey(Request), ct));
}

[ApiController]
[Route("api/v1/donations")]
[Authorize]
public sealed class DonationsController(IPaymentsService payments, ICurrentUserService user) : ControllerBase
{
    [HttpGet]
    [EnableRateLimiting(RateLimitPolicies.General)]
    public async Task<ActionResult<IReadOnlyList<DonationDto>>> List(CancellationToken ct) =>
        Ok(await payments.GetDonationsAsync(user.AccountId, ct));

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    public async Task<ActionResult<OperationResultDto>> Donate([FromBody] DonateRequest request, CancellationToken ct) =>
        Ok(await payments.DonateAsync(user.AccountId, request, IdempotencyHeaderHelper.ParseRequiredKey(Request), ct));
}

[ApiController]
[Route("api/v1/investments")]
[Authorize]
public sealed class InvestmentsController(IPaymentsService payments, ICurrentUserService user) : ControllerBase
{
    [HttpGet]
    [EnableRateLimiting(RateLimitPolicies.General)]
    public async Task<ActionResult<IReadOnlyList<FundInvestmentDto>>> List(CancellationToken ct) =>
        Ok(await payments.GetInvestmentsAsync(user.AccountId, ct));

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    public async Task<ActionResult<OperationResultDto>> Invest([FromBody] InvestRequest request, CancellationToken ct) =>
        Ok(await payments.InvestAsync(user.AccountId, request, IdempotencyHeaderHelper.ParseRequiredKey(Request), ct));
}
