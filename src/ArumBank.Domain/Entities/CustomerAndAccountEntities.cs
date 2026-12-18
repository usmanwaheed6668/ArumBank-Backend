using ArumBank.Domain.Abstractions;
using ArumBank.Domain.Exceptions;

namespace ArumBank.Domain.Entities;

public sealed class Customer : BaseEntity, IAuditable
{
    private Customer() { }

    public Customer(
        string fullName,
        string fatherOrHusbandName,
        string motherMaidenName,
        DateOnly dateOfBirth,
        string placeOfBirth,
        string gender,
        string cnicNumber,
        DateOnly cnicIssueDate,
        string mobileNumber,
        string email)
    {
        if (string.IsNullOrWhiteSpace(fullName)) throw new BusinessRuleException("Full name is required.");
        if (cnicIssueDate <= dateOfBirth) throw new BusinessRuleException("CNIC issue date must be after date of birth.");

        FullName = fullName.Trim();
        FatherOrHusbandName = fatherOrHusbandName.Trim();
        MotherMaidenName = motherMaidenName.Trim();
        DateOfBirth = dateOfBirth;
        PlaceOfBirth = placeOfBirth.Trim();
        Gender = gender.Trim();
        CNICNumber = cnicNumber.Trim();
        CNICIssueDate = cnicIssueDate;
        MobileNumber = mobileNumber.Trim();
        Email = email.Trim().ToLowerInvariant();
        IsSeededDummy = false;
        CreatedAt = DateTime.UtcNow;
    }

    public int CustomerId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string FatherOrHusbandName { get; private set; } = string.Empty;
    public string MotherMaidenName { get; private set; } = string.Empty;
    public DateOnly DateOfBirth { get; private set; }
    public string PlaceOfBirth { get; private set; } = string.Empty;
    public string Gender { get; private set; } = string.Empty;
    public string CNICNumber { get; private set; } = string.Empty;
    public DateOnly CNICIssueDate { get; private set; }
    public string MobileNumber { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public bool IsSeededDummy { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public override int Id => CustomerId;

    public void UpdateContact(string mobileNumber, string email)
    {
        MobileNumber = mobileNumber.Trim();
        Email = email.Trim().ToLowerInvariant();
        UpdatedAt = DateTime.UtcNow;
    }
}

public sealed class CustomerAddress : BaseEntity
{
    private CustomerAddress() { }

    public CustomerAddress(int customerId, string addressType, string streetAddress, int cityId, string? postalCode, bool isSameAsCurrent)
    {
        CustomerId = customerId;
        AddressType = addressType;
        StreetAddress = streetAddress.Trim();
        CityId = cityId;
        PostalCode = postalCode?.Trim();
        IsSameAsCurrent = isSameAsCurrent;
    }

    public int AddressId { get; private set; }
    public int CustomerId { get; private set; }
    public string AddressType { get; private set; } = string.Empty;
    public string StreetAddress { get; private set; } = string.Empty;
    public int CityId { get; private set; }
    public string? PostalCode { get; private set; }
    public bool IsSameAsCurrent { get; private set; }
    public override int Id => AddressId;
}

public sealed class UserLogin : BaseEntity
{
    private UserLogin() { }

    public UserLogin(int customerId, string username, string passwordHash)
    {
        CustomerId = customerId;
        Username = username.Trim();
        PasswordHash = passwordHash;
        SecurityStamp = Guid.NewGuid().ToString();
        IsVerified = false;
        IsLocked = false;
        FailedLoginAttempts = 0;
        CreatedAt = DateTime.UtcNow;
    }

    public int LoginId { get; private set; }
    public int CustomerId { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string? SecurityStamp { get; private set; }
    public bool IsVerified { get; private set; }
    public bool IsLocked { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTime? LockoutEndAt { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public override int Id => LoginId;

    public bool IsCurrentlyLocked(DateTime utcNow) =>
        IsLocked && (LockoutEndAt is null || LockoutEndAt > utcNow);

    public void MarkVerified()
    {
        IsVerified = true;
        SecurityStamp = Guid.NewGuid().ToString();
    }
}

public sealed class VerificationCode
{
    private VerificationCode() { }

    public VerificationCode(int customerId, string targetContact, string channel, string purpose, string codeHash, DateTime expiresAt)
    {
        CustomerId = customerId;
        TargetContact = targetContact;
        Channel = channel;
        Purpose = purpose;
        CodeHash = codeHash;
        Attempts = 0;
        ExpiresAt = expiresAt;
        IsUsed = false;
        CreatedAt = DateTime.UtcNow;
    }

    public long OtpId { get; private set; }
    public int CustomerId { get; private set; }
    public string TargetContact { get; private set; } = string.Empty;
    public string Channel { get; private set; } = string.Empty;
    public string Purpose { get; private set; } = string.Empty;
    public string CodeHash { get; private set; } = string.Empty;
    public byte Attempts { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public bool IsUsed { get; private set; }
    public DateTime? UsedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public void RegisterFailedAttempt() => Attempts++;

    public void MarkUsed()
    {
        IsUsed = true;
        UsedAt = DateTime.UtcNow;
    }
}

public sealed class RefreshToken
{
    private RefreshToken() { }

    public RefreshToken(int customerId, Guid familyId, string tokenHash, string jwtId, DateTime expiresAt, string? createdByIp, string? userAgent)
    {
        CustomerId = customerId;
        FamilyId = familyId;
        TokenHash = tokenHash;
        JwtId = jwtId;
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = expiresAt;
        CreatedByIp = createdByIp;
        UserAgent = userAgent;
    }

    public long RefreshTokenId { get; private set; }
    public int CustomerId { get; private set; }
    public Guid FamilyId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public string JwtId { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public string? CreatedByIp { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? RevokedByIp { get; private set; }
    public string? RevokeReason { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public bool IsActive(DateTime utcNow) => RevokedAt is null && ExpiresAt > utcNow;

    public void Revoke(string reason, string? ip, string? replacedByHash = null)
    {
        RevokedAt = DateTime.UtcNow;
        RevokeReason = reason;
        RevokedByIp = ip;
        ReplacedByTokenHash = replacedByHash;
    }
}

public sealed class Account : BaseEntity, IAuditable, IConcurrencyAware
{
    private Account() { }

    public Account(int customerId, int accountTypeId, string accountNumber, string iban, decimal initialDeposit)
    {
        if (initialDeposit < 0) throw new BusinessRuleException("Initial deposit cannot be negative.");

        CustomerId = customerId;
        AccountTypeId = accountTypeId;
        AccountNumber = accountNumber;
        IBAN = iban;
        Balance = 0m; // InitialDeposit is credited via usp_PostTransaction on activation
        InitialDeposit = initialDeposit;
        Currency = "PKR";
        AccountStatus = "Pending";
        CreatedAt = DateTime.UtcNow;
    }

    public int AccountId { get; private set; }
    public int CustomerId { get; private set; }
    public int AccountTypeId { get; private set; }
    public string AccountNumber { get; private set; } = string.Empty;
    public string IBAN { get; private set; } = string.Empty;
    public decimal Balance { get; private set; }
    public decimal InitialDeposit { get; private set; }
    public string Currency { get; private set; } = "PKR";
    public string AccountStatus { get; private set; } = "Pending";
    public DateTime? OpenedAt { get; private set; }
    public DateTime? BlockedAt { get; private set; }
    public string? BlockReason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public byte[] RowVer { get; private set; } = [];
    public override int Id => AccountId;

    public void Activate()
    {
        if (AccountStatus == "Active") return;
        if (AccountStatus != "Pending")
            throw new BusinessRuleException($"Cannot activate account from status '{AccountStatus}'.");

        AccountStatus = "Active";
        OpenedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Block(string reason)
    {
        AccountStatus = "Blocked";
        BlockedAt = DateTime.UtcNow;
        BlockReason = reason;
        UpdatedAt = DateTime.UtcNow;
    }
}
