using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ArumBank.Application.DTOs.Auth;
using ArumBank.Application.Interfaces;
using ArumBank.Application.Options;
using ArumBank.Domain.Entities;
using ArumBank.Domain.Exceptions;
using ArumBank.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ArumBank.Infrastructure.Services;

public sealed class SupabaseStorageService(
    HttpClient httpClient,
    IOptions<SupabaseSettings> supabaseOptions) : IStorageService
{
    private readonly SupabaseSettings _cfg = supabaseOptions.Value;

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_cfg.ProjectUrl) ||
            _cfg.ProjectUrl.Contains("YOUR-PROJECT-REF", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(_cfg.ServiceRoleKey) ||
            _cfg.ServiceRoleKey.Contains("REPLACE-VIA-USER-SECRETS", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(
                "Supabase Storage is not configured. Set Supabase:ProjectUrl and Supabase:ServiceRoleKey via User Secrets.");
        }
    }

    public async Task<string> UploadAsync(string objectPath, Stream content, string contentType, CancellationToken ct = default)
    {
        EnsureConfigured();

        var cleanPath = objectPath.TrimStart('/');
        var url = $"{_cfg.ProjectUrl.TrimEnd('/')}/storage/v1/object/{_cfg.Bucket}/{cleanPath}";

        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _cfg.ServiceRoleKey);
        req.Headers.Add("apikey", _cfg.ServiceRoleKey);
        req.Headers.Add("x-upsert", "true");

        var streamContent = new StreamContent(content);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        req.Content = streamContent;

        using var resp = await httpClient.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync(ct);
            throw new BusinessRuleException($"Supabase upload failed ({(int)resp.StatusCode}): {err}");
        }

        return cleanPath;
    }

    public async Task<string> CreateSignedUrlAsync(string objectPath, int expiresInSeconds, CancellationToken ct = default)
    {
        EnsureConfigured();

        var cleanPath = objectPath.TrimStart('/');
        var baseUrl = _cfg.ProjectUrl.TrimEnd('/');
        var url = $"{baseUrl}/storage/v1/object/sign/{_cfg.Bucket}/{cleanPath}";

        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _cfg.ServiceRoleKey);
        req.Headers.Add("apikey", _cfg.ServiceRoleKey);
        req.Content = JsonContent.Create(new { expiresIn = expiresInSeconds });

        using var resp = await httpClient.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync(ct);
            throw new BusinessRuleException($"Failed to generate signed URL ({(int)resp.StatusCode}): {err}");
        }

        using var json = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        if (!json.RootElement.TryGetProperty("signedURL", out var signedProp) &&
            !json.RootElement.TryGetProperty("signedUrl", out signedProp))
        {
            throw new BusinessRuleException("Supabase signed URL response did not contain signedURL.");
        }

        var signedPart = signedProp.GetString() ?? string.Empty;
        if (signedPart.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            return signedPart;

        return signedPart.StartsWith("/storage/v1", StringComparison.OrdinalIgnoreCase)
            ? $"{baseUrl}{signedPart}"
            : $"{baseUrl}/storage/v1{signedPart}";
    }
}

public sealed class DocumentService(
    BankingDbContext db,
    IStorageService storage,
    IOptions<SupabaseSettings> supabaseOptions) : IDocumentService
{
    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf", "image/jpeg", "image/png"
    };

    private static readonly HashSet<string> AllowedDocTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "CNIC_Front", "CNIC_Back", "Selfie", "Signature",
        "SalarySlip", "JobLetter", "BusinessProof", "FreelanceContract", "StudentDeclaration"
    };

    public async Task<IReadOnlyList<KycDocumentDto>> ListMyDocumentsAsync(int customerId, CancellationToken ct = default) =>
        await db.KycDocuments.AsNoTracking()
            .Where(d => d.CustomerId == customerId)
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new KycDocumentDto(
                d.DocumentId, d.CustomerId, d.AccountId, d.DocumentType, d.StoragePath,
                d.FileName, d.MimeType, d.FileSizeKB, d.VerificationStatus, d.UploadedAt, d.VerifiedAt))
            .ToListAsync(ct);

    public async Task<SignedUrlResponse> GetSignedUrlAsync(int customerId, int documentId, CancellationToken ct = default)
    {
        var doc = await db.KycDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.DocumentId == documentId, ct)
            ?? throw new NotFoundException("KYC document not found.");

        if (doc.CustomerId != customerId)
            throw new ForbiddenException("You do not have permission to access this document.");

        var ttl = supabaseOptions.Value.SignedUrlSeconds;
        var url = await storage.CreateSignedUrlAsync(doc.StoragePath, ttl, ct);
        return new SignedUrlResponse(doc.DocumentId, url, ttl);
    }

    public async Task<KycDocumentDto> UploadDocumentAsync(int customerId, int? accountId, KycFileUpload file, CancellationToken ct = default)
    {
        if (!AllowedDocTypes.Contains(file.DocumentType))
            throw new BusinessRuleException($"Invalid DocumentType '{file.DocumentType}'.");
        if (!AllowedMimeTypes.Contains(file.ContentType))
            throw new BusinessRuleException($"Unsupported file type '{file.ContentType}'. Allowed: PDF, JPEG, PNG.");
        if (file.Length <= 0 || file.Length > 5 * 1024 * 1024)
            throw new BusinessRuleException("File size must be between 1 byte and 5 MB.");

        var safeFileName = Path.GetFileName(file.FileName);
        var objectPath = $"kyc/{customerId}/{Guid.NewGuid():N}-{safeFileName}";
        var storedPath = await storage.UploadAsync(objectPath, file.Content, file.ContentType, ct);

        var sizeKb = Math.Max(1, (int)Math.Ceiling(file.Length / 1024.0));
        var entity = new KycDocument(customerId, accountId, file.DocumentType, storedPath, safeFileName, file.ContentType, sizeKb);
        db.KycDocuments.Add(entity);
        await db.SaveChangesAsync(ct);

        return new KycDocumentDto(
            entity.DocumentId, entity.CustomerId, entity.AccountId, entity.DocumentType, entity.StoragePath,
            entity.FileName, entity.MimeType, entity.FileSizeKB, entity.VerificationStatus, entity.UploadedAt, entity.VerifiedAt);
    }
}
