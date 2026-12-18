using ArumBank.Domain.Abstractions;

namespace ArumBank.Domain.Entities;

public sealed class ConsentLog : BaseEntity
{
    private ConsentLog() { }

    public ConsentLog(int customerId, int? accountId, string consentType, bool otpVerified, string? ipAddress)
    {
        CustomerId = customerId;
        AccountId = accountId;
        ConsentType = consentType;
        ConsentVersion = "v1.0";
        OtpVerified = otpVerified;
        AcceptedAt = DateTime.UtcNow;
        IpAddress = ipAddress;
    }

    public int ConsentId { get; private set; }
    public int CustomerId { get; private set; }
    public int? AccountId { get; private set; }
    public string ConsentType { get; private set; } = string.Empty;
    public string ConsentVersion { get; private set; } = "v1.0";
    public bool OtpVerified { get; private set; }
    public DateTime AcceptedAt { get; private set; }
    public string? IpAddress { get; private set; }
    public override int Id => ConsentId;
}

public sealed class KycDocument : BaseEntity
{
    private KycDocument() { }

    public KycDocument(int customerId, int? accountId, string documentType, string storagePath, string? fileName, string? mimeType, int? fileSizeKb)
    {
        CustomerId = customerId;
        AccountId = accountId;
        DocumentType = documentType;
        StoragePath = storagePath;
        FileName = fileName;
        MimeType = mimeType;
        FileSizeKB = fileSizeKb;
        VerificationStatus = "Pending";
        UploadedAt = DateTime.UtcNow;
    }

    public int DocumentId { get; private set; }
    public int CustomerId { get; private set; }
    public int? AccountId { get; private set; }
    public string DocumentType { get; private set; } = string.Empty;
    public string StoragePath { get; private set; } = string.Empty;
    public string? FileName { get; private set; }
    public string? MimeType { get; private set; }
    public int? FileSizeKB { get; private set; }
    public string VerificationStatus { get; private set; } = "Pending";
    public DateTime UploadedAt { get; private set; }
    public DateTime? VerifiedAt { get; private set; }
    public override int Id => DocumentId;
}

public sealed class CurrentAccountDetail
{
    private CurrentAccountDetail() { }

    public CurrentAccountDetail(int accountId, int occupationId, int incomeSourceId, string businessName, int businessCategoryId, string monthlyIncomeRange, int purposeId)
    {
        AccountId = accountId;
        OccupationId = occupationId;
        IncomeSourceId = incomeSourceId;
        BusinessName = businessName;
        BusinessCategoryId = businessCategoryId;
        MonthlyIncomeRange = monthlyIncomeRange;
        PurposeId = purposeId;
    }

    public int AccountId { get; private set; }
    public int OccupationId { get; private set; }
    public int IncomeSourceId { get; private set; }
    public string BusinessName { get; private set; } = string.Empty;
    public int BusinessCategoryId { get; private set; }
    public string MonthlyIncomeRange { get; private set; } = string.Empty;
    public int PurposeId { get; private set; }
}

public sealed class SavingAccountDetail
{
    private SavingAccountDetail() { }

    public SavingAccountDetail(int accountId, string customerCategory, int occupationId, int incomeSourceId, string monthlyIncomeRange)
    {
        AccountId = accountId;
        CustomerCategory = customerCategory;
        OccupationId = occupationId;
        IncomeSourceId = incomeSourceId;
        MonthlyIncomeRange = monthlyIncomeRange;
    }

    public int AccountId { get; private set; }
    public string CustomerCategory { get; private set; } = string.Empty;
    public int OccupationId { get; private set; }
    public int IncomeSourceId { get; private set; }
    public string MonthlyIncomeRange { get; private set; } = string.Empty;
}

public sealed class FreelancerAccountDetail
{
    private FreelancerAccountDetail() { }

    public FreelancerAccountDetail(int accountId, int primaryPlatformId, string natureOfWork, string sourceOfFunds, string expectedMonthlyInflow, bool selfDeclarationAccepted = true)
    {
        AccountId = accountId;
        PrimaryPlatformId = primaryPlatformId;
        NatureOfWork = natureOfWork;
        SourceOfFunds = sourceOfFunds;
        ExpectedMonthlyInflow = expectedMonthlyInflow;
        SelfDeclarationAccepted = selfDeclarationAccepted;
    }

    public int AccountId { get; private set; }
    public int PrimaryPlatformId { get; private set; }
    public string NatureOfWork { get; private set; } = string.Empty;
    public string SourceOfFunds { get; private set; } = string.Empty;
    public string ExpectedMonthlyInflow { get; private set; } = string.Empty;
    public bool SelfDeclarationAccepted { get; private set; }
}

public sealed class FreelancerProfileLink : BaseEntity
{
    private FreelancerProfileLink() { }

    public FreelancerProfileLink(int accountId, int platformId, string profileUrl)
    {
        AccountId = accountId;
        PlatformId = platformId;
        ProfileUrl = profileUrl;
        IsVerified = false;
        CreatedAt = DateTime.UtcNow;
    }

    public int ProfileLinkId { get; private set; }
    public int AccountId { get; private set; }
    public int PlatformId { get; private set; }
    public string ProfileUrl { get; private set; } = string.Empty;
    public bool IsVerified { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public override int Id => ProfileLinkId;
}
