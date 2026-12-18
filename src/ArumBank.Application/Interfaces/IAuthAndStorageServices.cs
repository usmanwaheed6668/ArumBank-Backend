using ArumBank.Application.DTOs.Auth;

namespace ArumBank.Application.Interfaces;

public interface ICurrentUserService
{
    bool IsAuthenticated { get; }
    int CustomerId { get; }
    int AccountId { get; }
    string Username { get; }
    string AccountType { get; }
    string? JwtId { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
}

public interface IJwtTokenGenerator
{
    (string Token, string JwtId, DateTime ExpiresAtUtc) GenerateAccessToken(
        int customerId, int accountId, string username, string accountType);
    string GenerateRefreshToken();
    string HashToken(string token);
}

public interface IAuthService
{
    Task<AuthTokenResponse> LoginAsync(LoginRequest request, string? ip, string? userAgent, CancellationToken ct = default);
    Task<AuthTokenResponse> RefreshAsync(RefreshTokenRequest request, string? ip, string? userAgent, CancellationToken ct = default);
    Task LogoutAsync(int customerId, string? jwtId, DateTime? jwtExpiresAtUtc, string? refreshToken, string? ip, CancellationToken ct = default);
    Task<SignupResponse> SignupAsync(SignupRequest request, IReadOnlyList<KycFileUpload> files, string? ip, CancellationToken ct = default);
    Task<AuthTokenResponse> VerifyOtpAsync(VerifyOtpRequest request, string? ip, string? userAgent, CancellationToken ct = default);
    Task<OtpSendResult> ResendOtpAsync(ResendOtpRequest request, CancellationToken ct = default);
}

public interface IOtpService
{
    Task<OtpSendResult> IssueSignupOtpAsync(int customerId, string email, CancellationToken ct = default);
    Task VerifySignupOtpAsync(int customerId, string otpCode, CancellationToken ct = default);
    Task<OtpSendResult> ResendSignupOtpAsync(int customerId, string email, CancellationToken ct = default);
}

public interface IEmailService
{
    Task SendOtpEmailAsync(string toEmail, string recipientName, string otpCode, int lifetimeSeconds, CancellationToken ct = default);
}

public interface IStorageService
{
    Task<string> UploadAsync(string objectPath, Stream content, string contentType, CancellationToken ct = default);
    Task<string> CreateSignedUrlAsync(string objectPath, int expiresInSeconds, CancellationToken ct = default);
}

public interface IDocumentService
{
    Task<IReadOnlyList<KycDocumentDto>> ListMyDocumentsAsync(int customerId, CancellationToken ct = default);
    Task<SignedUrlResponse> GetSignedUrlAsync(int customerId, int documentId, CancellationToken ct = default);
    Task<KycDocumentDto> UploadDocumentAsync(int customerId, int? accountId, KycFileUpload file, CancellationToken ct = default);
}
