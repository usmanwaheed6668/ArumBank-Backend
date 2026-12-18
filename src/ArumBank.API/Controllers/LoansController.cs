using ArumBank.API.Extensions;
using ArumBank.API.Security;
using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArumBank.API.Controllers;

[ApiController]
[Route("api/v1/loans")]
[Authorize]
public sealed class LoansController(
    ILoanService loanService,
    ICurrentUserService user,
    IValidator<ApplyLoanRequest> applyValidator) : ControllerBase
{
    [HttpGet]
    [EnableRateLimiting(RateLimitPolicies.General)]
    public async Task<ActionResult<LoansSummaryDto>> GetLoans(CancellationToken ct) =>
        Ok(await loanService.GetLoansAsync(user.CustomerId, user.AccountId, ct));

    [HttpGet("{loanId:int}/schedule")]
    [EnableRateLimiting(RateLimitPolicies.General)]
    public async Task<ActionResult<IReadOnlyList<LoanScheduleItemDto>>> GetSchedule(int loanId, CancellationToken ct) =>
        Ok(await loanService.GetScheduleAsync(user.AccountId, loanId, ct));

    [HttpPost("apply")]
    [Authorize(Policy = PolicyNames.CanRequestLoan)]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    public async Task<ActionResult<LoanApplicationResultDto>> Apply([FromBody] ApplyLoanRequest request, CancellationToken ct)
    {
        await applyValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await loanService.ApplyAsync(user.AccountId, request, ct));
    }

    [HttpPost("{applicationId:int}/disburse")]
    [Authorize(Policy = PolicyNames.CanRequestLoan)]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    public async Task<ActionResult<LoanDisburseResultDto>> Disburse(int applicationId, CancellationToken ct) =>
        Ok(await loanService.DisburseAsync(user.CustomerId, applicationId, ct));

    [HttpPost("installments/{installmentId:int}/pay")]
    [Authorize(Policy = PolicyNames.CanRequestLoan)]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    public async Task<ActionResult<OperationResultDto>> PayInstallment(int installmentId, CancellationToken ct) =>
        Ok(await loanService.PayInstallmentAsync(user.AccountId, installmentId, ct));
}
