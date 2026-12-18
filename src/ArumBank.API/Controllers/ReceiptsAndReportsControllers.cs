using ArumBank.API.Extensions;
using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.DTOs.Reports;
using ArumBank.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArumBank.API.Controllers;

[ApiController]
[Route("api/v1/receipts")]
[Authorize]
[EnableRateLimiting(RateLimitPolicies.General)]
public sealed class ReceiptsController(IReceiptReportService service, ICurrentUserService user) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<EReceiptDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<EReceiptDto>>> List(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Ok(await service.GetReceiptsAsync(user.AccountId, page, pageSize, ct));

    [HttpGet("{receiptId:long}")]
    [ProducesResponseType(typeof(EReceiptDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EReceiptDto>> GetById(long receiptId, CancellationToken ct) =>
        Ok(await service.GetReceiptAsync(user.AccountId, receiptId, ct));

    [HttpGet("{receiptId:long}/pdf")]
    [Produces("application/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadPdf(long receiptId, CancellationToken ct)
    {
        var pdf = await service.GetReceiptPdfAsync(user.AccountId, receiptId, ct);
        return File(pdf.Content, pdf.ContentType, pdf.FileName);
    }
}

[ApiController]
[Route("api/v1/reports")]
[Authorize]
[EnableRateLimiting(RateLimitPolicies.General)]
public sealed class ReportsController(IReceiptReportService service, ICurrentUserService user) : ControllerBase
{
    [HttpGet("statement/pdf")]
    [Produces("application/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DownloadStatementPdf(
        [FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var from = fromDate ?? today.AddMonths(-1);
        var to = toDate ?? today;

        var pdf = await service.GenerateStatementPdfAsync(user.CustomerId, user.AccountId, from, to, ct);
        return File(pdf.Content, pdf.ContentType, pdf.FileName);
    }
}
