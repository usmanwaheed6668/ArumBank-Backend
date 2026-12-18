using ArumBank.API.Extensions;
using ArumBank.Application.DTOs.Auth;
using ArumBank.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArumBank.API.Controllers;

[ApiController]
[Route("api/v1/documents")]
[Authorize]
[EnableRateLimiting(RateLimitPolicies.General)]
public sealed class DocumentsController(IDocumentService documentService, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<KycDocumentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<KycDocumentDto>>> ListMine(CancellationToken ct) =>
        Ok(await documentService.ListMyDocumentsAsync(currentUser.CustomerId, ct));

    [HttpGet("{documentId:int}/signed-url")]
    [ProducesResponseType(typeof(SignedUrlResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SignedUrlResponse>> GetSignedUrl(int documentId, CancellationToken ct) =>
        Ok(await documentService.GetSignedUrlAsync(currentUser.CustomerId, documentId, ct));

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(KycDocumentDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<KycDocumentDto>> Upload(
        [FromForm] string documentType,
        [FromForm] bool linkToAccount,
        IFormFile file,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest("A non-empty file is required.");

        await using var stream = file.OpenReadStream();
        var upload = new KycFileUpload(documentType, file.FileName, file.ContentType, file.Length, stream);
        int? accountId = linkToAccount ? currentUser.AccountId : null;

        var doc = await documentService.UploadDocumentAsync(currentUser.CustomerId, accountId, upload, ct);
        return CreatedAtAction(nameof(GetSignedUrl), new { documentId = doc.DocumentId }, doc);
    }
}
