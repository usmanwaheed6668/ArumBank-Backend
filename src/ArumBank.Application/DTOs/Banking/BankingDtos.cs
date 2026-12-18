namespace ArumBank.Application.DTOs.Banking;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

// ---------- Dashboard & Profile ----------
public sealed record CustomerDashboardDto(
    string Username,
    int CustomerId,
    string FullName,
    int AccountId,
    string AccountNumber,
    string IBAN,
    string AccountTypeName,
    decimal Balance,
    string Currency,
    string AccountStatus,
    decimal DailyTransactionLimit,
    decimal MonthlyTransactionLimit,
    decimal SpentToday,
    decimal RemainingDailyLimit,
    int UnreadNotifications,
    int ActiveLoans);

/// <summary>Abstract base for polymorphic account profile views (BaseAccountProfile).</summary>
public abstract record BaseAccountProfileDto
{
    public string Username { get; init; } = string.Empty;
    public int CustomerId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string FatherOrHusbandName { get; init; } = string.Empty;
    public string MotherMaidenName { get; init; } = string.Empty;
    public DateTime DateOfBirth { get; init; }
    public string PlaceOfBirth { get; init; } = string.Empty;
    public string Gender { get; init; } = string.Empty;
    public string CNICNumber { get; init; } = string.Empty;
    public DateTime CNICIssueDate { get; init; }
    public string MobileNumber { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? CurrentAddress { get; init; }
    public string? CurrentCity { get; init; }
    public string? CurrentProvince { get; init; }
    public string? PermanentAddress { get; init; }
    public int AccountId { get; init; }
    public string AccountNumber { get; init; } = string.Empty;
    public string IBAN { get; init; } = string.Empty;
    public string AccountTypeName { get; init; } = string.Empty;
    public decimal Balance { get; init; }
    public decimal InitialDeposit { get; init; }
    public string AccountStatus { get; init; } = string.Empty;
    public DateTime? OpenedAt { get; init; }
    public decimal DailyTransactionLimit { get; init; }
    public decimal MonthlyTransactionLimit { get; init; }
    public decimal? MaxBalanceLimit { get; init; }
    public string RowVerBase64 { get; set; } = string.Empty;
}

public sealed record AsaanAccountProfileDto : BaseAccountProfileDto;

public sealed record CurrentAccountProfileDto : BaseAccountProfileDto
{
    public string OccupationName { get; init; } = string.Empty;
    public string IncomeSource { get; init; } = string.Empty;
    public string BusinessName { get; init; } = string.Empty;
    public string BusinessCategory { get; init; } = string.Empty;
    public string MonthlyIncomeRange { get; init; } = string.Empty;
    public string AccountPurpose { get; init; } = string.Empty;
}

public sealed record SavingAccountProfileDto : BaseAccountProfileDto
{
    public string CustomerCategory { get; init; } = string.Empty;
    public string OccupationName { get; init; } = string.Empty;
    public string IncomeSource { get; init; } = string.Empty;
    public string MonthlyIncomeRange { get; init; } = string.Empty;
}

public sealed record FreelancerAccountProfileDto : BaseAccountProfileDto
{
    public string PrimaryPlatform { get; init; } = string.Empty;
    public string NatureOfWork { get; init; } = string.Empty;
    public string SourceOfFunds { get; init; } = string.Empty;
    public string ExpectedMonthlyInflow { get; init; } = string.Empty;
}

public sealed record UpdateContactRequest(string MobileNumber, string Email, string? RowVerBase64);

// ---------- Transactions & Transfers ----------
public sealed record TransactionQuery(
    int Page = 1,
    int PageSize = 20,
    string? TransactionType = null,
    string? Direction = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    string SortBy = "CreatedAt",
    string SortDir = "desc");

public sealed record TransactionDto(
    long TransactionId,
    string ReferenceNumber,
    string TransactionType,
    string Direction,
    decimal Amount,
    decimal BalanceBefore,
    decimal BalanceAfter,
    string Status,
    string? Description,
    string CountryCode,
    DateTime CreatedAt);

public sealed record TransferRequest(int? ToAccountId, string? ToAccountNumber, decimal Amount, string? Description);
public sealed record DepositWithdrawRequest(decimal Amount, string? Description, string CountryCode = "PK");
public sealed record OperationResultDto(long TransactionId, string Message);

// ---------- Bills, TopUps, Donations, Investments ----------
public sealed record BillDto(int BillId, int BillerId, string BillerName, string Category, string ConsumerNumber, string ConsumerName, string BillingMonth, DateOnly DueDate, decimal AmountDue, string BillStatus);
public sealed record PayBillRequest(int BillId);

public sealed record MobileTopUpDto(long TopUpId, int OperatorId, string OperatorName, string MobileNumber, decimal Amount, long TransactionId, string Status, DateTime CreatedAt);
public sealed record MobileTopUpRequest(int OperatorId, string MobileNumber, decimal Amount);

public sealed record DonationDto(long DonationId, int CharityId, string CharityName, decimal Amount, long TransactionId, DateTime DonatedAt);
public sealed record DonateRequest(int CharityId, decimal Amount);

public sealed record FundInvestmentDto(int InvestmentId, int FundId, string FundName, decimal UnitsPurchased, decimal UnitPriceAtPurchase, decimal TotalAmount, long TransactionId, string Status, DateTime InvestedAt);
public sealed record InvestRequest(int FundId, decimal Amount);

// ---------- Loans ----------
public sealed record LoanOverviewDto(
    int CustomerId, string FullName, string AccountNumber, string LoanType,
    int LoanId, decimal PrincipalAmount, decimal InterestRate, int TenureMonths,
    decimal TotalPayable, decimal RemainingBalance, DateTime StartDate, string LoanStatus,
    int? NextInstallmentNo, DateTime? NextDueDate, decimal? NextAmountDue);

public sealed record LoanApplicationDto(
    int ApplicationId, int LoanTypeId, decimal RequestedAmount, int TenureMonths,
    string? Purpose, string ApplicationStatus, string? DecisionReason, DateTime AppliedAt, DateTime? ReviewedAt);

public sealed record LoansSummaryDto(IReadOnlyList<LoanOverviewDto> ActiveLoans, IReadOnlyList<LoanApplicationDto> Applications);

public sealed record LoanScheduleItemDto(int InstallmentNumber, DateTime DueDate, decimal AmountDue, string Status, decimal BalanceAfterInstallment);
public sealed record ApplyLoanRequest(int LoanTypeId, decimal RequestedAmount, int TenureMonths, string? Purpose);
public sealed record LoanApplicationResultDto(int ApplicationId, string ApplicationStatus);
public sealed record LoanDisburseResultDto(int LoanId, string Message);

// ---------- Cards, Cheques, Beneficiaries, Notifications ----------
public sealed record CardDto(int CardId, int CardTypeId, string CardTypeName, string MaskedCardNumber, string CardHolderName, byte ExpiryMonth, short ExpiryYear, decimal DailySpendLimit, string CardStatus, DateTime RequestedAt, DateTime? IssuedAt);
public sealed record RequestCardRequest(int CardTypeId);
public sealed record UpdateCardStatusRequest(string CardStatus);

public sealed record ChequeBookDto(int ChequeBookId, int StartLeafNumber, int EndLeafNumber, int LeafCount, string RequestStatus, DateTime RequestedAt, DateTime? IssuedAt);
public sealed record RequestChequeBookRequest(int LeafCount);
public sealed record ClearChequeRequest(string PayeeName, decimal Amount);

public sealed record BeneficiaryDto(int BeneficiaryId, string Nickname, string BankName, string AccountNumberOrIBAN, string AccountTitle, bool IsFavorite, DateTime CreatedAt);
public sealed record CreateBeneficiaryRequest(string Nickname, string BankName, string AccountNumberOrIBAN, string AccountTitle, bool IsFavorite);

public sealed record NotificationDto(long NotificationId, string Title, string Message, string NotificationType, bool IsRead, DateTime CreatedAt);
