using ArumBank.API.Extensions;
using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArumBank.API.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
[Authorize]
[EnableRateLimiting(RateLimitPolicies.General)]
public sealed class DashboardController(IProfileService profileService, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(CustomerDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerDashboardDto>> Get(CancellationToken ct) =>
        Ok(await profileService.GetDashboardAsync(currentUser.CustomerId, currentUser.AccountId, ct));
}

[ApiController]
[Route("api/v1/profile")]
[Authorize]
[EnableRateLimiting(RateLimitPolicies.General)]
public sealed class ProfileController(
    IProfileService profileService,
    ICurrentUserService currentUser,
    IValidator<UpdateContactRequest> contactValidator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(BaseAccountProfileDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseAccountProfileDto>> Get(CancellationToken ct) =>
        Ok(await profileService.GetProfileAsync(currentUser.AccountId, currentUser.AccountType, ct));

    [HttpPut("contact")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateContact([FromBody] UpdateContactRequest request, CancellationToken ct)
    {
        await contactValidator.ValidateAndThrowAsync(request, ct);
        await profileService.UpdateContactAsync(currentUser.CustomerId, currentUser.AccountId, request, ct);
        return NoContent();
    }
}
