using ArumBank.Application.DTOs.Banking;
using ArumBank.Domain.Enums;

namespace ArumBank.Application.Interfaces;

/// <summary>Polymorphic dashboard/profile view provider per account type.</summary>
public interface IDashboardProfileProvider
{
    AccountTypeKind Kind { get; }
    Task<BaseAccountProfileDto?> GetProfileAsync(int accountId, CancellationToken ct = default);
}

public interface IDashboardProfileProviderFactory
{
    IDashboardProfileProvider Resolve(string accountTypeName);
}

public interface IProfileService
{
    Task<CustomerDashboardDto> GetDashboardAsync(int customerId, int accountId, CancellationToken ct = default);
    Task<BaseAccountProfileDto> GetProfileAsync(int accountId, string accountTypeName, CancellationToken ct = default);
    Task UpdateContactAsync(int customerId, int accountId, UpdateContactRequest request, CancellationToken ct = default);
}

public interface ITransactionService
{
    Task<PagedResult<TransactionDto>> GetTransactionsAsync(int accountId, TransactionQuery query, CancellationToken ct = default);
    Task TransferAsync(int fromAccountId, TransferRequest request, Guid idempotencyKey, CancellationToken ct = default);
    Task<OperationResultDto> DepositAsync(int accountId, DepositWithdrawRequest request, Guid idempotencyKey, CancellationToken ct = default);
    Task<OperationResultDto> WithdrawAsync(int accountId, DepositWithdrawRequest request, Guid idempotencyKey, CancellationToken ct = default);
}

public interface IPaymentsService
{
    Task<IReadOnlyList<BillDto>> GetUnpaidBillsAsync(string? consumerNumber, int? billerId, CancellationToken ct = default);
    Task<OperationResultDto> PayBillAsync(int accountId, PayBillRequest request, Guid idempotencyKey, CancellationToken ct = default);
    Task<PagedResult<MobileTopUpDto>> GetTopUpsAsync(int accountId, int page, int pageSize, CancellationToken ct = default);
    Task<OperationResultDto> TopUpAsync(int accountId, MobileTopUpRequest request, Guid idempotencyKey, CancellationToken ct = default);
    Task<IReadOnlyList<DonationDto>> GetDonationsAsync(int accountId, CancellationToken ct = default);
    Task<OperationResultDto> DonateAsync(int accountId, DonateRequest request, Guid idempotencyKey, CancellationToken ct = default);
    Task<IReadOnlyList<FundInvestmentDto>> GetInvestmentsAsync(int accountId, CancellationToken ct = default);
    Task<OperationResultDto> InvestAsync(int accountId, InvestRequest request, Guid idempotencyKey, CancellationToken ct = default);
}

public interface ILoanService
{
    Task<LoansSummaryDto> GetLoansAsync(int customerId, int accountId, CancellationToken ct = default);
    Task<IReadOnlyList<LoanScheduleItemDto>> GetScheduleAsync(int accountId, int loanId, CancellationToken ct = default);
    Task<LoanApplicationResultDto> ApplyAsync(int accountId, ApplyLoanRequest request, CancellationToken ct = default);
    Task<LoanDisburseResultDto> DisburseAsync(int customerId, int applicationId, CancellationToken ct = default);
    Task<OperationResultDto> PayInstallmentAsync(int accountId, int installmentId, CancellationToken ct = default);
}

public interface ICardChequeService
{
    Task<IReadOnlyList<CardDto>> GetCardsAsync(int accountId, CancellationToken ct = default);
    Task<int> RequestCardAsync(int accountId, RequestCardRequest request, CancellationToken ct = default);
    Task UpdateCardStatusAsync(int accountId, int cardId, UpdateCardStatusRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ChequeBookDto>> GetChequeBooksAsync(int accountId, CancellationToken ct = default);
    Task<int> RequestChequeBookAsync(int accountId, RequestChequeBookRequest request, CancellationToken ct = default);
    Task<OperationResultDto> ClearChequeAsync(int accountId, int chequeId, ClearChequeRequest request, CancellationToken ct = default);
}

public interface IBeneficiaryNotificationService
{
    Task<IReadOnlyList<BeneficiaryDto>> GetBeneficiariesAsync(int customerId, CancellationToken ct = default);
    Task<BeneficiaryDto> CreateBeneficiaryAsync(int customerId, CreateBeneficiaryRequest request, CancellationToken ct = default);
    Task DeleteBeneficiaryAsync(int customerId, int beneficiaryId, CancellationToken ct = default);
    Task<PagedResult<NotificationDto>> GetNotificationsAsync(int customerId, int page, int pageSize, CancellationToken ct = default);
    Task MarkNotificationReadAsync(int customerId, long notificationId, CancellationToken ct = default);
}
