using System.Data;
using System.Security.Cryptography;
using ArumBank.Application.DTOs.Auth;
using ArumBank.Application.Interfaces;
using ArumBank.Application.Options;
using ArumBank.Application.Security;
using ArumBank.Application.Strategies;
using ArumBank.Domain.Entities;
using ArumBank.Domain.Enums;
using ArumBank.Domain.Exceptions;
using ArumBank.Domain.Interfaces;
using ArumBank.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ArumBank.Infrastructure.Services;

public sealed class AuthService(
    BankingDbContext db,
    ISqlConnectionFactory sqlFactory,
    IJwtTokenGenerator jwtGenerator,
    IOtpService otpService,
    IDocumentService documentService,
    ICacheService cache,
    IAccountOnboardingStrategyFactory strategyFactory,
    IOptions<JwtSettings> jwtOptions) : IAuthService
{
    private readonly JwtSettings _jwt = jwtOptions.Value;

    public async Task<AuthTokenResponse> LoginAsync(LoginRequest request, string? ip, string? userAgent, CancellationToken ct = default)
    {
        var username = request.Username.Trim();
        var login = await db.UserLogins.FirstOrDefaultAsync(u => u.Username == username, ct);
        if (login is null)
            throw new UnauthorizedAccessException("Invalid username or password.");

        var now = DateTime.UtcNow;
        if (login.IsCurrentlyLocked(now))
        {
            db.LoginHistories.Add(new LoginHistory(login.LoginId, ip, TruncateUa(userAgent), "Failed", "Account locked"));
            await db.SaveChangesAsync(ct);
            throw new BusinessRuleException($"Account is locked until {login.LockoutEndAt:yyyy-MM-dd HH:mm:ss} UTC due to multiple failed attempts.");
        }

        if (!login.IsVerified)
            throw new BusinessRuleException("Account is not verified. Please complete OTP verification first.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, login.PasswordHash))
        {
            // Trigger trg_LoginHistory_AfterInsert increments FailedLoginAttempts and locks after 5 failures
            db.LoginHistories.Add(new LoginHistory(login.LoginId, ip, TruncateUa(userAgent), "Failed", "Invalid password"));
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedAccessException("Invalid username or password.");
        }

        db.LoginHistories.Add(new LoginHistory(login.LoginId, ip, TruncateUa(userAgent), "Success"));
        await db.SaveChangesAsync(ct);

        return await IssueTokenPairAsync(login.CustomerId, username, null, ip, userAgent, ct);
    }

    public async Task<AuthTokenResponse> RefreshAsync(RefreshTokenRequest request, string? ip, string? userAgent, CancellationToken ct = default)
    {
        var incomingHash = jwtGenerator.HashToken(request.RefreshToken);
        var existing = await db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == incomingHash, ct);
        if (existing is null)
            throw new UnauthorizedAccessException("Invalid refresh token.");

        var now = DateTime.UtcNow;
        if (existing.RevokedAt is not null)
        {
            // Token reuse detected -> revoke entire token family
            var family = await db.RefreshTokens
                .Where(r => r.CustomerId == existing.CustomerId && r.FamilyId == existing.FamilyId && r.RevokedAt == null)
                .ToListAsync(ct);
            foreach (var tok in family)
                tok.Revoke("ReuseDetected", ip);
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedAccessException("Refresh token reuse detected. Session family has been revoked.");
        }

        if (existing.ExpiresAt <= now)
            throw new UnauthorizedAccessException("Refresh token has expired.");

        var login = await db.UserLogins.AsNoTracking()
            .FirstOrDefaultAsync(u => u.CustomerId == existing.CustomerId, ct)
            ?? throw new UnauthorizedAccessException("User login not found.");

        var pair = await IssueTokenPairAsync(existing.CustomerId, login.Username, existing.FamilyId, ip, userAgent, ct);
        var newHash = jwtGenerator.HashToken(pair.RefreshToken);
        existing.Revoke("Rotated", ip, newHash);
        await db.SaveChangesAsync(ct);

        return pair;
    }

    public async Task LogoutAsync(int customerId, string? jwtId, DateTime? jwtExpiresAtUtc, string? refreshToken, string? ip, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(jwtId))
        {
            var ttl = jwtExpiresAtUtc.HasValue && jwtExpiresAtUtc.Value > DateTime.UtcNow
                ? jwtExpiresAtUtc.Value - DateTime.UtcNow
                : TimeSpan.FromMinutes(_jwt.AccessTokenMinutes);
            await cache.SetStringAsync($"jwt:blacklist:{jwtId}", "1", ttl, ct);
        }

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var hash = jwtGenerator.HashToken(refreshToken);
            var existing = await db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == hash && r.CustomerId == customerId, ct);
            if (existing is not null && existing.RevokedAt is null)
            {
                existing.Revoke("Logout", ip);
                await db.SaveChangesAsync(ct);
            }
        }
    }

    public async Task<SignupResponse> SignupAsync(SignupRequest request, IReadOnlyList<KycFileUpload> files, string? ip, CancellationToken ct = default)
    {
        var typeName = request.AccountType.Trim();
        var accountType = await db.AccountTypes.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TypeName == typeName && t.IsActive, ct)
            ?? throw new NotFoundException($"AccountType '{typeName}' not found.");

        var strategy = strategyFactory.Resolve(typeName);
        strategy.Validate(request, files, accountType);

        // Validate KYC files upfront before creating DB records
        if (!files.Any(f => f.DocumentType.Equals("CNIC_Front", StringComparison.OrdinalIgnoreCase)) ||
            !files.Any(f => f.DocumentType.Equals("CNIC_Back", StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException("Both CNIC_Front and CNIC_Back KYC files are required.");
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var username = request.Username.Trim();
        var cnic = request.CNICNumber.Trim();
        var mobile = request.MobileNumber.Trim();

        if (await db.UserLogins.AnyAsync(u => u.Username == username, ct))
            throw new ConflictException("Username is already taken.");
        if (await db.Customers.AnyAsync(c => c.CNICNumber == cnic || c.Email == email || c.MobileNumber == mobile, ct))
            throw new ConflictException("A customer with the same CNIC, Email, or Mobile number already exists.");

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 10);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        Customer customer;
        Account account;

        try
        {
            customer = new Customer(
                InputSanitizer.Clean(request.FullName, 150)!,
                InputSanitizer.Clean(request.FatherOrHusbandName, 150)!,
                InputSanitizer.Clean(request.MotherMaidenName, 150)!,
                request.DateOfBirth,
                InputSanitizer.Clean(request.PlaceOfBirth, 100)!,
                request.Gender.Trim(),
                cnic,
                request.CNICIssueDate,
                mobile,
                email);

            db.Customers.Add(customer);
            await db.SaveChangesAsync(ct);

            var currStreet = InputSanitizer.Clean(request.CurrentStreetAddress, 300)!;
            db.CustomerAddresses.Add(new CustomerAddress(
                customer.CustomerId, "Current", currStreet, request.CurrentCityId,
                InputSanitizer.Clean(request.CurrentPostalCode, 20), false));

            if (request.PermanentSameAsCurrent)
            {
                db.CustomerAddresses.Add(new CustomerAddress(
                    customer.CustomerId, "Permanent", currStreet, request.CurrentCityId,
                    InputSanitizer.Clean(request.CurrentPostalCode, 20), true));
            }
            else
            {
                var permStreet = InputSanitizer.Clean(request.PermanentStreetAddress, 300)!;
                db.CustomerAddresses.Add(new CustomerAddress(
                    customer.CustomerId, "Permanent", permStreet, request.PermanentCityId!.Value,
                    InputSanitizer.Clean(request.PermanentPostalCode, 20), false));
            }

            db.UserLogins.Add(new UserLogin(customer.CustomerId, username, passwordHash));

            var typeIdx = AccountTypeNames.TryParse(typeName, out var k) ? ((int)k).ToString() : "9";
            var accNo = $"10{typeIdx}{customer.CustomerId:D9}";
            var iban = await GenerateIbanAsync("ARUM", accNo, ct);

            account = new Account(customer.CustomerId, accountType.AccountTypeId, accNo, iban, request.InitialDeposit);
            db.Accounts.Add(account);
            await db.SaveChangesAsync(ct);

            await strategy.PersistDetailsAsync(request, account, ct);

            db.ConsentLogs.Add(new ConsentLog(customer.CustomerId, account.AccountId, "TermsAndConditions", false, ip));
            db.ConsentLogs.Add(new ConsentLog(customer.CustomerId, account.AccountId, "PrivacyPolicy", false, ip));
            if (strategy.Kind == AccountTypeKind.FreelancerDigital)
                db.ConsentLogs.Add(new ConsentLog(customer.CustomerId, account.AccountId, "FreelancerSelfDeclaration", false, ip));
            await db.SaveChangesAsync(ct);

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }

        // Upload KYC files to Supabase private bucket 'banking-docs' & record metadata
        foreach (var file in files)
        {
            var accountScoped = file.DocumentType is "CNIC_Front" or "CNIC_Back" or "Selfie" or "Signature"
                ? (int?)null
                : account.AccountId;
            await documentService.UploadDocumentAsync(customer.CustomerId, accountScoped, file, ct);
        }

        var otp = await otpService.IssueSignupOtpAsync(customer.CustomerId, customer.Email, ct);

        return new SignupResponse(
            customer.CustomerId,
            account.AccountId,
            account.AccountNumber,
            account.IBAN,
            typeName,
            otp.ExpiresAtUtc,
            otp.LifetimeSeconds,
            "Signup created. Please verify the 6-digit OTP sent to your email within 60 seconds.");
    }

    public async Task<AuthTokenResponse> VerifyOtpAsync(VerifyOtpRequest request, string? ip, string? userAgent, CancellationToken ct = default)
    {
        await otpService.VerifySignupOtpAsync(request.CustomerId, request.OtpCode, ct);

        var login = await db.UserLogins.FirstOrDefaultAsync(u => u.CustomerId == request.CustomerId, ct)
            ?? throw new NotFoundException("User login not found.");
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.CustomerId == request.CustomerId, ct)
            ?? throw new NotFoundException("Account not found.");

        login.MarkVerified();
        account.Activate();
        await db.SaveChangesAsync(ct);

        if (account.InitialDeposit > 0 && account.Balance == 0)
        {
            using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
            var p = new DynamicParameters();
            p.Add("@AccountId", account.AccountId);
            p.Add("@TransactionType", "InitialDeposit");
            p.Add("@Direction", "Credit");
            p.Add("@Amount", account.InitialDeposit);
            p.Add("@Description", "Initial deposit on account activation");
            p.Add("@IdempotencyKey", Guid.NewGuid());
            p.Add("@CountryCode", "PK");
            p.Add("@TransactionId", dbType: DbType.Int64, direction: ParameterDirection.Output);

            await conn.ExecuteAsync(new CommandDefinition(
                "dbo.usp_PostTransaction", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        return await IssueTokenPairAsync(login.CustomerId, login.Username, null, ip, userAgent, ct);
    }

    public async Task<OtpSendResult> ResendOtpAsync(ResendOtpRequest request, CancellationToken ct = default)
    {
        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == request.CustomerId, ct)
            ?? throw new NotFoundException("Customer not found.");

        var login = await db.UserLogins.AsNoTracking()
            .FirstOrDefaultAsync(u => u.CustomerId == request.CustomerId, ct)
            ?? throw new NotFoundException("User login not found.");

        if (login.IsVerified)
            throw new BusinessRuleException("Account is already verified.");

        return await otpService.ResendSignupOtpAsync(customer.CustomerId, customer.Email, ct);
    }

    private async Task<AuthTokenResponse> IssueTokenPairAsync(
        int customerId, string username, Guid? existingFamilyId, string? ip, string? userAgent, CancellationToken ct)
    {
        var info = await (
            from a in db.Accounts.AsNoTracking()
            join t in db.AccountTypes.AsNoTracking() on a.AccountTypeId equals t.AccountTypeId
            join c in db.Customers.AsNoTracking() on a.CustomerId equals c.CustomerId
            where a.CustomerId == customerId && a.AccountStatus == "Active"
            select new { a.AccountId, t.TypeName, c.FullName }
        ).FirstOrDefaultAsync(ct) ?? throw new BusinessRuleException("No active account found for this user.");

        var (accessToken, jti, accessExp) = jwtGenerator.GenerateAccessToken(customerId, info.AccountId, username, info.TypeName);
        var rawRefresh = jwtGenerator.GenerateRefreshToken();
        var refreshHash = jwtGenerator.HashToken(rawRefresh);
        var refreshExp = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays);
        var familyId = existingFamilyId ?? Guid.NewGuid();

        db.RefreshTokens.Add(new RefreshToken(customerId, familyId, refreshHash, jti, refreshExp, ip, TruncateUa(userAgent)));
        await db.SaveChangesAsync(ct);

        await cache.SetStringAsync($"session:active:{customerId}:{jti}", "1", TimeSpan.FromMinutes(_jwt.AccessTokenMinutes), ct);

        return new AuthTokenResponse(
            accessToken, rawRefresh, accessExp, refreshExp,
            customerId, info.AccountId, username, info.FullName, info.TypeName);
    }

    private async Task<string> GenerateIbanAsync(string bankCode, string accountNumber, CancellationToken ct)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var iban = await conn.ExecuteScalarAsync<string>(new CommandDefinition(
            "SELECT dbo.fn_GenerateIBAN(@BankCode, @AccountNumber)",
            new { BankCode = bankCode, AccountNumber = accountNumber }, cancellationToken: ct));
        return iban ?? throw new InvalidOperationException("Failed to generate IBAN.");
    }

    private static string? TruncateUa(string? ua) =>
        string.IsNullOrWhiteSpace(ua) ? null : ua.Length <= 250 ? ua : ua[..250];
}
