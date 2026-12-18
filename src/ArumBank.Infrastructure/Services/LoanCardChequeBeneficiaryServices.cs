using System.Data;
using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.Interfaces;
using ArumBank.Application.Security;
using ArumBank.Domain.Entities;
using ArumBank.Domain.Exceptions;
using ArumBank.Domain.Interfaces;
using ArumBank.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace ArumBank.Infrastructure.Services;

public sealed class LoanService(BankingDbContext db, ISqlConnectionFactory sqlFactory) : ILoanService
{
    public async Task<LoansSummaryDto> GetLoansAsync(int customerId, int accountId, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var active = (await conn.QueryAsync<LoanOverviewDto>(new CommandDefinition(
            "SELECT * FROM dbo.vw_LoanOverview WHERE CustomerId = @CustomerId ORDER BY LoanId DESC",
            new { CustomerId = customerId }, cancellationToken: ct))).ToList();

        var apps = await db.LoanApplications.AsNoTracking()
            .Where(a => a.AccountId == accountId)
            .OrderByDescending(a => a.AppliedAt)
            .Select(a => new LoanApplicationDto(
                a.ApplicationId, a.LoanTypeId, a.RequestedAmount, a.TenureMonths,
                a.Purpose, a.ApplicationStatus, a.DecisionReason, a.AppliedAt, a.ReviewedAt))
            .ToListAsync(ct);

        return new LoansSummaryDto(active, apps);
    }

    public async Task<IReadOnlyList<LoanScheduleItemDto>> GetScheduleAsync(int accountId, int loanId, CancellationToken ct = default)
    {
        var loan = await db.Loans.AsNoTracking().FirstOrDefaultAsync(l => l.LoanId == loanId, ct)
            ?? throw new NotFoundException("Loan not found.");
        if (loan.AccountId != accountId)
            throw new ForbiddenException("You do not have permission to view this loan schedule.");

        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var rows = await conn.QueryAsync<LoanScheduleItemDto>(new CommandDefinition(
            "SELECT InstallmentNumber, DueDate, AmountDue, Status, BalanceAfterInstallment FROM dbo.fn_GetLoanSchedule(@LoanId) ORDER BY InstallmentNumber",
            new { LoanId = loanId }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<LoanApplicationResultDto> ApplyAsync(int accountId, ApplyLoanRequest request, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@AccountId", accountId);
        p.Add("@LoanTypeId", request.LoanTypeId);
        p.Add("@RequestedAmount", request.RequestedAmount);
        p.Add("@TenureMonths", request.TenureMonths);
        p.Add("@Purpose", InputSanitizer.Clean(request.Purpose, 255));
        p.Add("@ApplicationId", dbType: DbType.Int32, direction: ParameterDirection.Output);
        p.Add("@ApplicationStatus", dbType: DbType.String, size: 20, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_ApplyForLoan", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));

        return new LoanApplicationResultDto(p.Get<int>("@ApplicationId"), p.Get<string>("@ApplicationStatus"));
    }

    public async Task<LoanDisburseResultDto> DisburseAsync(int customerId, int applicationId, CancellationToken ct = default)
    {
        var app = await db.LoanApplications.AsNoTracking().FirstOrDefaultAsync(a => a.ApplicationId == applicationId, ct)
            ?? throw new NotFoundException("Loan application not found.");
        if (app.CustomerId != customerId)
            throw new ForbiddenException("You do not have permission to disburse this loan.");

        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@ApplicationId", applicationId);
        p.Add("@LoanId", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_DisburseLoan", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));

        return new LoanDisburseResultDto(p.Get<int>("@LoanId"), "Loan disbursed.");
    }

    public async Task<OperationResultDto> PayInstallmentAsync(int accountId, int installmentId, CancellationToken ct = default)
    {
        var ownerAccountId = await (
            from i in db.LoanInstallments.AsNoTracking()
            join l in db.Loans.AsNoTracking() on i.LoanId equals l.LoanId
            where i.InstallmentId == installmentId
            select (int?)l.AccountId
        ).FirstOrDefaultAsync(ct);

        if (ownerAccountId is null) throw new NotFoundException("Installment not found.");
        if (ownerAccountId.Value != accountId)
            throw new ForbiddenException("You do not have permission to pay this installment.");

        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@InstallmentId", installmentId);
        p.Add("@TransactionId", dbType: DbType.Int64, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_PayInstallment", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));

        return new OperationResultDto(p.Get<long>("@TransactionId"), "Installment paid.");
    }
}

public sealed class CardChequeService(BankingDbContext db, ISqlConnectionFactory sqlFactory) : ICardChequeService
{
    private static readonly HashSet<string> AllowedCardStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Active", "Blocked"
    };

    public async Task<IReadOnlyList<CardDto>> GetCardsAsync(int accountId, CancellationToken ct = default) =>
        await (from c in db.Cards.AsNoTracking()
               join t in db.CardTypes.AsNoTracking() on c.CardTypeId equals t.CardTypeId
               where c.AccountId == accountId
               orderby c.RequestedAt descending
               select new CardDto(c.CardId, c.CardTypeId, t.TypeName, c.MaskedCardNumber, c.CardHolderName,
                   c.ExpiryMonth, c.ExpiryYear, c.DailySpendLimit, c.CardStatus, c.RequestedAt, c.IssuedAt))
            .ToListAsync(ct);

    public async Task<int> RequestCardAsync(int accountId, RequestCardRequest request, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@AccountId", accountId);
        p.Add("@CardTypeId", request.CardTypeId);
        p.Add("@CardId", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_RequestCard", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return p.Get<int>("@CardId");
    }

    public async Task UpdateCardStatusAsync(int accountId, int cardId, UpdateCardStatusRequest request, CancellationToken ct = default)
    {
        if (!AllowedCardStatuses.Contains(request.CardStatus))
            throw new BusinessRuleException("CardStatus can only be changed to 'Active' or 'Blocked'.");

        var card = await db.Cards.FirstOrDefaultAsync(c => c.CardId == cardId, ct)
            ?? throw new NotFoundException("Card not found.");
        if (card.AccountId != accountId)
            throw new ForbiddenException("You do not have permission to update this card.");

        card.UpdateStatus(request.CardStatus.Trim());
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ChequeBookDto>> GetChequeBooksAsync(int accountId, CancellationToken ct = default) =>
        await db.ChequeBooks.AsNoTracking()
            .Where(cb => cb.AccountId == accountId)
            .OrderByDescending(cb => cb.RequestedAt)
            .Select(cb => new ChequeBookDto(cb.ChequeBookId, cb.StartLeafNumber, cb.EndLeafNumber, cb.LeafCount, cb.RequestStatus, cb.RequestedAt, cb.IssuedAt))
            .ToListAsync(ct);

    public async Task<int> RequestChequeBookAsync(int accountId, RequestChequeBookRequest request, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@AccountId", accountId);
        p.Add("@LeafCount", request.LeafCount);
        p.Add("@ChequeBookId", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_RequestChequeBook", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return p.Get<int>("@ChequeBookId");
    }

    public async Task<OperationResultDto> ClearChequeAsync(int accountId, int chequeId, ClearChequeRequest request, CancellationToken ct = default)
    {
        var ownerAccountId = await (
            from c in db.Cheques.AsNoTracking()
            join cb in db.ChequeBooks.AsNoTracking() on c.ChequeBookId equals cb.ChequeBookId
            where c.ChequeId == chequeId
            select (int?)cb.AccountId
        ).FirstOrDefaultAsync(ct);

        if (ownerAccountId is null) throw new NotFoundException("Cheque not found.");
        if (ownerAccountId.Value != accountId)
            throw new ForbiddenException("You do not have permission to clear this cheque.");

        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@ChequeId", chequeId);
        p.Add("@PayeeName", InputSanitizer.Clean(request.PayeeName, 150) ?? throw new BusinessRuleException("PayeeName is required."));
        p.Add("@Amount", request.Amount);
        p.Add("@TransactionId", dbType: DbType.Int64, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_ClearCheque", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return new OperationResultDto(p.Get<long>("@TransactionId"), "Cheque cleared.");
    }
}

public sealed class BeneficiaryNotificationService(BankingDbContext db) : IBeneficiaryNotificationService
{
    public async Task<IReadOnlyList<BeneficiaryDto>> GetBeneficiariesAsync(int customerId, CancellationToken ct = default) =>
        await db.Beneficiaries.AsNoTracking()
            .Where(b => b.CustomerId == customerId)
            .OrderByDescending(b => b.IsFavorite).ThenBy(b => b.Nickname)
            .Select(b => new BeneficiaryDto(b.BeneficiaryId, b.Nickname, b.BankName, b.AccountNumberOrIBAN, b.AccountTitle, b.IsFavorite, b.CreatedAt))
            .ToListAsync(ct);

    public async Task<BeneficiaryDto> CreateBeneficiaryAsync(int customerId, CreateBeneficiaryRequest request, CancellationToken ct = default)
    {
        var entity = new Beneficiary(
            customerId,
            InputSanitizer.Clean(request.Nickname, 100)!,
            InputSanitizer.Clean(request.BankName, 100)!,
            request.AccountNumberOrIBAN.Trim(),
            InputSanitizer.Clean(request.AccountTitle, 150)!,
            request.IsFavorite);
        db.Beneficiaries.Add(entity);
        await db.SaveChangesAsync(ct);

        return new BeneficiaryDto(entity.BeneficiaryId, entity.Nickname, entity.BankName, entity.AccountNumberOrIBAN, entity.AccountTitle, entity.IsFavorite, entity.CreatedAt);
    }

    public async Task DeleteBeneficiaryAsync(int customerId, int beneficiaryId, CancellationToken ct = default)
    {
        var entity = await db.Beneficiaries.FirstOrDefaultAsync(b => b.BeneficiaryId == beneficiaryId, ct)
            ?? throw new NotFoundException("Beneficiary not found.");
        if (entity.CustomerId != customerId)
            throw new ForbiddenException("You do not have permission to delete this beneficiary.");

        db.Beneficiaries.Remove(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<NotificationDto>> GetNotificationsAsync(int customerId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var q = db.Notifications.AsNoTracking()
            .Where(n => n.CustomerId == customerId)
            .OrderByDescending(n => n.CreatedAt);

        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(n => new NotificationDto(n.NotificationId, n.Title, n.Message, n.NotificationType, n.IsRead, n.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<NotificationDto>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task MarkNotificationReadAsync(int customerId, long notificationId, CancellationToken ct = default)
    {
        var n = await db.Notifications.FirstOrDefaultAsync(x => x.NotificationId == notificationId, ct)
            ?? throw new NotFoundException("Notification not found.");
        if (n.CustomerId != customerId)
            throw new ForbiddenException("You do not have permission to update this notification.");

        n.MarkRead();
        await db.SaveChangesAsync(ct);
    }
}
