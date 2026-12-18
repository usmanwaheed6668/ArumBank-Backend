using ArumBank.API.Extensions;
using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArumBank.API.Controllers;

internal static class IdempotencyHeaderHelper
{
    public static Guid ParseRequiredKey(HttpRequest request)
    {
        var raw = request.Headers["Idempotency-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(raw) || !Guid.TryParse(raw, out var key))
            throw new BadHttpRequestException("A valid GUID 'Idempotency-Key' header is required.");
        return key;
    }
}

[ApiController]
[Route("api/v1/transactions")]
[Authorize]
public sealed class TransactionsController(
    ITransactionService txnService,
    ICurrentUserService currentUser,
    IValidator<TransferRequest> transferValidator,
    IValidator<DepositWithdrawRequest> dwValidator) : ControllerBase
{
    [HttpGet]
    [EnableRateLimiting(RateLimitPolicies.General)]
    [ProducesResponseType(typeof(PagedResult<TransactionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TransactionDto>>> List([FromQuery] TransactionQuery query, CancellationToken ct) =>
        Ok(await txnService.GetTransactionsAsync(currentUser.AccountId, query, ct));

    [HttpPost("transfer")]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Transfer([FromBody] TransferRequest request, CancellationToken ct)
    {
        await transferValidator.ValidateAndThrowAsync(request, ct);
        var key = IdempotencyHeaderHelper.ParseRequiredKey(Request);
        await txnService.TransferAsync(currentUser.AccountId, request, key, ct);
        return Ok(new { message = "Transfer completed.", idempotencyKey = key });
    }

    [HttpPost("deposit")]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    [ProducesResponseType(typeof(OperationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OperationResultDto>> Deposit([FromBody] DepositWithdrawRequest request, CancellationToken ct)
    {
        await dwValidator.ValidateAndThrowAsync(request, ct);
        var key = IdempotencyHeaderHelper.ParseRequiredKey(Request);
        return Ok(await txnService.DepositAsync(currentUser.AccountId, request, key, ct));
    }

    [HttpPost("withdraw")]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    [ProducesResponseType(typeof(OperationResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<OperationResultDto>> Withdraw([FromBody] DepositWithdrawRequest request, CancellationToken ct)
    {
        await dwValidator.ValidateAndThrowAsync(request, ct);
        var key = IdempotencyHeaderHelper.ParseRequiredKey(Request);
        return Ok(await txnService.WithdrawAsync(currentUser.AccountId, request, key, ct));
    }
}
