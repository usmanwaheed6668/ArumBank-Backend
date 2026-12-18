using System.Security.Cryptography;
using System.Text;
using ArumBank.Application.DTOs.Auth;
using ArumBank.Application.Interfaces;
using ArumBank.Application.Options;
using ArumBank.Domain.Entities;
using ArumBank.Domain.Exceptions;
using ArumBank.Domain.Interfaces;
using ArumBank.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ArumBank.Infrastructure.Services;

/// <summary>
/// Hybrid Redis + SQL Server OTP flow:
///   - Redis holds the fast-path SHA-256 OTP hash with exact 60s TTL + attempt counter + resend cooldown.
///   - SQL Server dbo.VerificationCode keeps the permanent audit trail.
/// </summary>
public sealed class HybridOtpService(
    ICacheService cache,
    BankingDbContext db,
    IEmailService emailService,
    IOptions<OtpSettings> otpOptions) : IOtpService
{
    private readonly OtpSettings _otp = otpOptions.Value;

    private static string OtpKey(int customerId) => $"otp:signup:{customerId}";
    private static string AttemptsKey(int customerId) => $"otp:signup:attempts:{customerId}";
    private static string CooldownKey(int customerId) => $"otp:resend:cooldown:{customerId}";

    private static string HashOtp(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code))).ToLowerInvariant();

    public async Task<OtpSendResult> IssueSignupOtpAsync(int customerId, string email, CancellationToken ct = default)
    {
        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException("Customer not found.");

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var hash = HashOtp(code);
        var ttl = TimeSpan.FromSeconds(_otp.LifetimeSeconds);
        var expiresAt = DateTime.UtcNow.Add(ttl);

        await cache.SetStringAsync(OtpKey(customerId), hash, ttl, ct);
        await cache.RemoveAsync(AttemptsKey(customerId), ct);

        db.VerificationCodes.Add(new VerificationCode(customerId, email, "Email", "Signup", hash, expiresAt));
        await db.SaveChangesAsync(ct);

        await emailService.SendOtpEmailAsync(email, customer.FullName, code, _otp.LifetimeSeconds, ct);

        return new OtpSendResult(expiresAt, _otp.LifetimeSeconds);
    }

    public async Task VerifySignupOtpAsync(int customerId, string otpCode, CancellationToken ct = default)
    {
        var storedHash = await cache.GetStringAsync(OtpKey(customerId), ct);
        if (storedHash is null)
            throw new BusinessRuleException("OTP has expired or was not issued. Please request a new OTP.");

        var attemptsStr = await cache.GetStringAsync(AttemptsKey(customerId), ct);
        var attempts = int.TryParse(attemptsStr, out var a) ? a : 0;
        if (attempts >= _otp.MaxAttempts)
            throw new BusinessRuleException("Maximum OTP attempts exceeded. Please request a new OTP.");

        var latestSqlOtp = await db.VerificationCodes
            .Where(v => v.CustomerId == customerId && v.Purpose == "Signup" && !v.IsUsed)
            .OrderByDescending(v => v.OtpId)
            .FirstOrDefaultAsync(ct);

        var candidateHash = HashOtp(otpCode.Trim());
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(storedHash),
                Encoding.UTF8.GetBytes(candidateHash)))
        {
            var newAttempts = await cache.IncrementWithTtlAsync(AttemptsKey(customerId), TimeSpan.FromSeconds(_otp.LifetimeSeconds), ct);
            if (latestSqlOtp is not null)
            {
                latestSqlOtp.RegisterFailedAttempt();
                await db.SaveChangesAsync(ct);
            }

            if (newAttempts >= _otp.MaxAttempts)
            {
                await cache.RemoveAsync(OtpKey(customerId), ct);
                throw new BusinessRuleException("Maximum OTP attempts exceeded. Please request a new OTP.");
            }

            throw new BusinessRuleException($"Invalid OTP code. {_otp.MaxAttempts - newAttempts} attempt(s) remaining.");
        }

        await cache.RemoveAsync(OtpKey(customerId), ct);
        await cache.RemoveAsync(AttemptsKey(customerId), ct);

        if (latestSqlOtp is not null)
        {
            latestSqlOtp.MarkUsed();
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<OtpSendResult> ResendSignupOtpAsync(int customerId, string email, CancellationToken ct = default)
    {
        var cooldown = await cache.GetStringAsync(CooldownKey(customerId), ct);
        if (cooldown is not null)
            throw new BusinessRuleException($"Please wait {_otp.ResendCooldownSeconds} seconds before requesting another OTP.");

        await cache.RemoveAsync(OtpKey(customerId), ct);
        await cache.RemoveAsync(AttemptsKey(customerId), ct);
        await cache.SetStringAsync(CooldownKey(customerId), "1", TimeSpan.FromSeconds(_otp.ResendCooldownSeconds), ct);

        return await IssueSignupOtpAsync(customerId, email, ct);
    }
}
