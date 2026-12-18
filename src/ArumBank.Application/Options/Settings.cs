using System.ComponentModel.DataAnnotations;

namespace ArumBank.Application.Options;

/// <summary>Strongly typed settings. All are validated at startup (ValidateOnStart); no secrets are hardcoded.</summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    [Required, MinLength(1)] public string Issuer { get; init; } = "ArumBank";
    [Required, MinLength(1)] public string Audience { get; init; } = "ArumBank.Clients";

    /// <summary>HMAC-SHA256 signing key. Minimum 32 chars. Supply via User Secrets / env var.</summary>
    [Required, MinLength(32)] public string SigningKey { get; init; } = string.Empty;

    [Range(1, 120)] public int AccessTokenMinutes { get; init; } = 15;
    [Range(1, 90)] public int RefreshTokenDays { get; init; } = 7;
}

public sealed class SupabaseSettings
{
    public const string SectionName = "Supabase";

    [Required, Url] public string ProjectUrl { get; init; } = string.Empty;
    [Required, MinLength(10)] public string ServiceRoleKey { get; init; } = string.Empty;
    [Required] public string Bucket { get; init; } = "banking-docs";
    [Range(30, 3600)] public int SignedUrlSeconds { get; init; } = 300; // 5 minutes
}

public sealed class RedisSettings
{
    public const string SectionName = "Redis";

    [Required] public string ConnectionString { get; init; } = "localhost:6379";
    public string InstanceName { get; init; } = "arum:";
}

public sealed class EmailSettings
{
    public const string SectionName = "Email";

    /// <summary>When Host is empty the Development fallback only logs the message (OTP) to the console.</summary>
    public string Host { get; init; } = string.Empty;
    [Range(1, 65535)] public int Port { get; init; } = 587;
    public bool UseStartTls { get; init; } = true;
    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    [Required] public string FromAddress { get; init; } = "no-reply@arumbank.pk";
    [Required] public string FromName { get; init; } = "ARUM Bank";
}

public sealed class OtpSettings
{
    public const string SectionName = "Otp";

    [Range(10, 600)] public int LifetimeSeconds { get; init; } = 60;
    [Range(1, 10)] public int MaxAttempts { get; init; } = 3;
    [Range(5, 300)] public int ResendCooldownSeconds { get; init; } = 30;
}

public sealed class CorsSettings
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; init; } = ["http://localhost:3000", "http://localhost:5173"];
}

public sealed class DatabaseSettings
{
    public const string SectionName = "ConnectionStrings";

    [Required] public string BankingDb { get; init; } = string.Empty;
}
