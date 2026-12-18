using ArumBank.Domain.Entities;

namespace ArumBank.Application.DTOs.Auth;

public sealed record LoginRequest(string Username, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string? RefreshToken);

public sealed record VerifyOtpRequest(int CustomerId, string OtpCode);

public sealed record ResendOtpRequest(int CustomerId);

public sealed record AuthTokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAt,
    DateTime RefreshTokenExpiresAt,
    int CustomerId,
    int AccountId,
    string Username,
    string FullName,
    string AccountType);

public sealed record SignupResponse(
    int CustomerId,
    int AccountId,
    string AccountNumber,
    string IBAN,
    string AccountType,
    DateTime OtpExpiresAtUtc,
    int OtpLifetimeSeconds,
    string Message);

public sealed record OtpSendResult(DateTime ExpiresAtUtc, int LifetimeSeconds);

public sealed record FreelancerLinkInput(int PlatformId, string ProfileUrl);

public sealed class SignupRequest
{
    public string FullName { get; set; } = string.Empty;
    public string FatherOrHusbandName { get; set; } = string.Empty;
    public string MotherMaidenName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string PlaceOfBirth { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string CNICNumber { get; set; } = string.Empty;
    public DateOnly CNICIssueDate { get; set; }
    public string MobileNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public string CurrentStreetAddress { get; set; } = string.Empty;
    public int CurrentCityId { get; set; }
    public string? CurrentPostalCode { get; set; }
    public bool PermanentSameAsCurrent { get; set; } = true;
    public string? PermanentStreetAddress { get; set; }
    public int? PermanentCityId { get; set; }
    public string? PermanentPostalCode { get; set; }

    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public decimal InitialDeposit { get; set; }

    // Current Account fields
    public int? OccupationId { get; set; }
    public int? IncomeSourceId { get; set; }
    public string? BusinessName { get; set; }
    public int? BusinessCategoryId { get; set; }
    public string? MonthlyIncomeRange { get; set; }
    public int? PurposeId { get; set; }

    // Saving Account field
    public string? CustomerCategory { get; set; }

    // Freelancer Account fields
    public int? PrimaryPlatformId { get; set; }
    public string? NatureOfWork { get; set; }
    public string? SourceOfFunds { get; set; }
    public string? ExpectedMonthlyInflow { get; set; }
    public List<FreelancerLinkInput>? ProfileLinks { get; set; }

    // Consent
    public bool AcceptTermsAndPrivacy { get; set; } = true;
    public bool FreelancerSelfDeclarationAccepted { get; set; }
}

public sealed record KycFileUpload(
    string DocumentType,
    string FileName,
    string ContentType,
    long Length,
    Stream Content);

public sealed record KycDocumentDto(
    int DocumentId,
    int CustomerId,
    int? AccountId,
    string DocumentType,
    string StoragePath,
    string? FileName,
    string? MimeType,
    int? FileSizeKB,
    string VerificationStatus,
    DateTime UploadedAt,
    DateTime? VerifiedAt);

public sealed record SignedUrlResponse(int DocumentId, string SignedUrl, int ExpiresInSeconds);
