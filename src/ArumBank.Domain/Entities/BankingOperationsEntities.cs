using ArumBank.Domain.Abstractions;

namespace ArumBank.Domain.Entities;

public sealed class Beneficiary : BaseEntity
{
    private Beneficiary() { }

    public Beneficiary(int customerId, string nickname, string bankName, string accountNumberOrIban, string accountTitle, bool isFavorite = false)
    {
        CustomerId = customerId;
        Nickname = nickname.Trim();
        BankName = bankName.Trim();
        AccountNumberOrIBAN = accountNumberOrIban.Trim();
        AccountTitle = accountTitle.Trim();
        IsFavorite = isFavorite;
        CreatedAt = DateTime.UtcNow;
    }

    public int BeneficiaryId { get; private set; }
    public int CustomerId { get; private set; }
    public string Nickname { get; private set; } = string.Empty;
    public string BankName { get; private set; } = string.Empty;
    public string AccountNumberOrIBAN { get; private set; } = string.Empty;
    public string AccountTitle { get; private set; } = string.Empty;
    public bool IsFavorite { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public override int Id => BeneficiaryId;
}

public sealed class Transaction
{
    public long TransactionId { get; private set; }
    public int AccountId { get; private set; }
    public int? CounterpartyAccountId { get; private set; }
    public int? BeneficiaryId { get; private set; }
    public Guid IdempotencyKey { get; private set; }
    public string ReferenceNumber { get; private set; } = string.Empty;
    public string TransactionType { get; private set; } = string.Empty;
    public string Direction { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public decimal BalanceBefore { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string CountryCode { get; private set; } = "PK";
    public DateTime CreatedAt { get; private set; }
}

public sealed class EReceipt
{
    public long ReceiptId { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;
    public long TransactionId { get; private set; }
    public int AccountId { get; private set; }
    public string ReceiptType { get; private set; } = string.Empty;
    public string? RecipientSummary { get; private set; }
    public string? StoragePath { get; private set; }
    public DateTime GeneratedAt { get; private set; }
}

public sealed class ReportLog : BaseEntity
{
    private ReportLog() { }

    public ReportLog(int customerId, int accountId, string reportType, DateOnly fromDate, DateOnly toDate, string? storagePath = null)
    {
        CustomerId = customerId;
        AccountId = accountId;
        ReportType = reportType;
        FromDate = fromDate;
        ToDate = toDate;
        StoragePath = storagePath;
        GeneratedAt = DateTime.UtcNow;
    }

    public int ReportId { get; private set; }
    public int CustomerId { get; private set; }
    public int AccountId { get; private set; }
    public string ReportType { get; private set; } = string.Empty;
    public DateOnly FromDate { get; private set; }
    public DateOnly ToDate { get; private set; }
    public string? StoragePath { get; private set; }
    public DateTime GeneratedAt { get; private set; }
    public override int Id => ReportId;
}

public sealed class Card : BaseEntity
{
    public int CardId { get; private set; }
    public int AccountId { get; private set; }
    public int CardTypeId { get; private set; }
    public string MaskedCardNumber { get; private set; } = string.Empty;
    public string CardHolderName { get; private set; } = string.Empty;
    public byte ExpiryMonth { get; private set; }
    public short ExpiryYear { get; private set; }
    public decimal DailySpendLimit { get; private set; }
    public string CardStatus { get; private set; } = string.Empty;
    public DateTime RequestedAt { get; private set; }
    public DateTime? IssuedAt { get; private set; }
    public override int Id => CardId;

    public void UpdateStatus(string status) => CardStatus = status;
}

public sealed class ChequeBook : BaseEntity
{
    public int ChequeBookId { get; private set; }
    public int AccountId { get; private set; }
    public int StartLeafNumber { get; private set; }
    public int EndLeafNumber { get; private set; }
    public int LeafCount { get; private set; }
    public string RequestStatus { get; private set; } = string.Empty;
    public DateTime RequestedAt { get; private set; }
    public DateTime? IssuedAt { get; private set; }
    public override int Id => ChequeBookId;
}

public sealed class Cheque : BaseEntity
{
    public int ChequeId { get; private set; }
    public int ChequeBookId { get; private set; }
    public string ChequeNumber { get; private set; } = string.Empty;
    public string? PayeeName { get; private set; }
    public decimal? Amount { get; private set; }
    public DateOnly? IssueDate { get; private set; }
    public string ChequeStatus { get; private set; } = string.Empty;
    public long? TransactionId { get; private set; }
    public override int Id => ChequeId;
}

public sealed class Bill : BaseEntity
{
    public int BillId { get; private set; }
    public int BillerId { get; private set; }
    public string ConsumerNumber { get; private set; } = string.Empty;
    public string ConsumerName { get; private set; } = string.Empty;
    public string BillingMonth { get; private set; } = string.Empty;
    public DateOnly DueDate { get; private set; }
    public decimal AmountDue { get; private set; }
    public string BillStatus { get; private set; } = string.Empty;
    public override int Id => BillId;
}

public sealed class BillPayment
{
    public long BillPaymentId { get; private set; }
    public int AccountId { get; private set; }
    public int BillId { get; private set; }
    public long TransactionId { get; private set; }
    public decimal PaidAmount { get; private set; }
    public DateTime PaidAt { get; private set; }
    public string Status { get; private set; } = string.Empty;
}

public sealed class MobileTopUp
{
    public long TopUpId { get; private set; }
    public int AccountId { get; private set; }
    public int OperatorId { get; private set; }
    public string MobileNumber { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public long TransactionId { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
}

public sealed class LoanApplication : BaseEntity
{
    public int ApplicationId { get; private set; }
    public int CustomerId { get; private set; }
    public int AccountId { get; private set; }
    public int LoanTypeId { get; private set; }
    public decimal RequestedAmount { get; private set; }
    public int TenureMonths { get; private set; }
    public string? Purpose { get; private set; }
    public string ApplicationStatus { get; private set; } = string.Empty;
    public string? DecisionReason { get; private set; }
    public DateTime AppliedAt { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public override int Id => ApplicationId;
}

public sealed class Loan : BaseEntity
{
    public int LoanId { get; private set; }
    public int ApplicationId { get; private set; }
    public int AccountId { get; private set; }
    public decimal PrincipalAmount { get; private set; }
    public decimal InterestRate { get; private set; }
    public decimal TotalPayable { get; private set; }
    public decimal RemainingBalance { get; private set; }
    public int TenureMonths { get; private set; }
    public DateOnly StartDate { get; private set; }
    public long? DisbursementTransactionId { get; private set; }
    public string LoanStatus { get; private set; } = string.Empty;
    public override int Id => LoanId;
}

public sealed class LoanInstallment : BaseEntity
{
    public int InstallmentId { get; private set; }
    public int LoanId { get; private set; }
    public int InstallmentNumber { get; private set; }
    public DateOnly DueDate { get; private set; }
    public decimal AmountDue { get; private set; }
    public decimal? PaidAmount { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public long? TransactionId { get; private set; }
    public override int Id => InstallmentId;
}

public sealed class Donation
{
    public long DonationId { get; private set; }
    public int AccountId { get; private set; }
    public int CharityId { get; private set; }
    public decimal Amount { get; private set; }
    public long TransactionId { get; private set; }
    public DateTime DonatedAt { get; private set; }
}

public sealed class FundInvestment : BaseEntity
{
    public int InvestmentId { get; private set; }
    public int AccountId { get; private set; }
    public int FundId { get; private set; }
    public decimal UnitsPurchased { get; private set; }
    public decimal UnitPriceAtPurchase { get; private set; }
    public decimal TotalAmount { get; private set; }
    public long TransactionId { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public DateTime InvestedAt { get; private set; }
    public override int Id => InvestmentId;
}

public sealed class LoginHistory
{
    private LoginHistory() { }

    public LoginHistory(int loginId, string? ipAddress, string? deviceInfo, string loginStatus, string? failureReason = null)
    {
        LoginId = loginId;
        IpAddress = ipAddress;
        DeviceInfo = deviceInfo;
        LoginStatus = loginStatus;
        FailureReason = failureReason;
        AttemptedAt = DateTime.UtcNow;
    }

    public long LoginHistoryId { get; private set; }
    public int LoginId { get; private set; }
    public string? IpAddress { get; private set; }
    public string? DeviceInfo { get; private set; }
    public string LoginStatus { get; private set; } = string.Empty;
    public string? FailureReason { get; private set; }
    public DateTime AttemptedAt { get; private set; }
}

public sealed class Notification
{
    public long NotificationId { get; private set; }
    public int CustomerId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string NotificationType { get; private set; } = string.Empty;
    public bool IsRead { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public void MarkRead() => IsRead = true;
}

public sealed class AuditLog
{
    public long AuditId { get; private set; }
    public string TableName { get; private set; } = string.Empty;
    public string RecordId { get; private set; } = string.Empty;
    public string ActionType { get; private set; } = string.Empty;
    public string? OldValue { get; private set; }
    public string? NewValue { get; private set; }
    public string ChangedBy { get; private set; } = string.Empty;
    public DateTime ChangedAt { get; private set; }
}
