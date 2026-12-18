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
[Route("api/v1/cards")]
[Authorize]
public sealed class CardsController(ICardChequeService service, ICurrentUserService user) : ControllerBase
{
    [HttpGet]
    [EnableRateLimiting(RateLimitPolicies.General)]
    public async Task<ActionResult<IReadOnlyList<CardDto>>> List(CancellationToken ct) =>
        Ok(await service.GetCardsAsync(user.AccountId, ct));

    [HttpPost("request")]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    public async Task<IActionResult> RequestCard([FromBody] RequestCardRequest request, CancellationToken ct)
    {
        var cardId = await service.RequestCardAsync(user.AccountId, request, ct);
        return Created($"/api/v1/cards/{cardId}", new { cardId });
    }

    [HttpPatch("{cardId:int}/status")]
    [EnableRateLimiting(RateLimitPolicies.General)]
    public async Task<IActionResult> UpdateStatus(int cardId, [FromBody] UpdateCardStatusRequest request, CancellationToken ct)
    {
        await service.UpdateCardStatusAsync(user.AccountId, cardId, request, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class ChequesController(ICardChequeService service, ICurrentUserService user) : ControllerBase
{
    [HttpGet("chequebooks")]
    [EnableRateLimiting(RateLimitPolicies.General)]
    public async Task<ActionResult<IReadOnlyList<ChequeBookDto>>> ListChequeBooks(CancellationToken ct) =>
        Ok(await service.GetChequeBooksAsync(user.AccountId, ct));

    [HttpPost("chequebooks/request")]
    [Authorize(Policy = PolicyNames.CanRequestChequeBook)]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    public async Task<IActionResult> RequestChequeBook([FromBody] RequestChequeBookRequest request, CancellationToken ct)
    {
        var chequeBookId = await service.RequestChequeBookAsync(user.AccountId, request, ct);
        return Created($"/api/v1/chequebooks/{chequeBookId}", new { chequeBookId });
    }

    [HttpPost("cheques/{chequeId:int}/clear")]
    [Authorize(Policy = PolicyNames.CanRequestChequeBook)]
    [EnableRateLimiting(RateLimitPolicies.Transaction)]
    public async Task<ActionResult<OperationResultDto>> ClearCheque(int chequeId, [FromBody] ClearChequeRequest request, CancellationToken ct) =>
        Ok(await service.ClearChequeAsync(user.AccountId, chequeId, request, ct));
}

[ApiController]
[Route("api/v1/beneficiaries")]
[Authorize]
[EnableRateLimiting(RateLimitPolicies.General)]
public sealed class BeneficiariesController(
    IBeneficiaryNotificationService service,
    ICurrentUserService user,
    IValidator<CreateBeneficiaryRequest> validator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BeneficiaryDto>>> List(CancellationToken ct) =>
        Ok(await service.GetBeneficiariesAsync(user.CustomerId, ct));

    [HttpPost]
    public async Task<ActionResult<BeneficiaryDto>> Create([FromBody] CreateBeneficiaryRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var created = await service.CreateBeneficiaryAsync(user.CustomerId, request, ct);
        return Created($"/api/v1/beneficiaries/{created.BeneficiaryId}", created);
    }

    [HttpDelete("{beneficiaryId:int}")]
    public async Task<IActionResult> Delete(int beneficiaryId, CancellationToken ct)
    {
        await service.DeleteBeneficiaryAsync(user.CustomerId, beneficiaryId, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
[EnableRateLimiting(RateLimitPolicies.General)]
public sealed class NotificationsController(IBeneficiaryNotificationService service, ICurrentUserService user) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationDto>>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Ok(await service.GetNotificationsAsync(user.CustomerId, page, pageSize, ct));

    [HttpPatch("{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id, CancellationToken ct)
    {
        await service.MarkNotificationReadAsync(user.CustomerId, id, ct);
        return NoContent();
    }
}
