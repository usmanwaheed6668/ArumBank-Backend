using System.Data;
using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.Interfaces;
using ArumBank.Application.Security;
using ArumBank.Domain.Exceptions;
using ArumBank.Domain.Interfaces;
using ArumBank.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace ArumBank.Infrastructure.Services;

public sealed class TransactionService(BankingDbContext db, ISqlConnectionFactory sqlFactory) : ITransactionService
{
    public async Task<PagedResult<TransactionDto>> GetTransactionsAsync(int accountId, TransactionQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var q = db.Transactions.AsNoTracking().Where(t => t.AccountId == accountId);

        if (!string.IsNullOrWhiteSpace(query.TransactionType))
            q = q.Where(t => t.TransactionType == query.TransactionType.Trim());
        if (!string.IsNullOrWhiteSpace(query.Direction))
            q = q.Where(t => t.Direction == query.Direction.Trim());
        if (query.FromDate.HasValue)
            q = q.Where(t => t.CreatedAt >= query.FromDate.Value);
        if (query.ToDate.HasValue)
            q = q.Where(t => t.CreatedAt <= query.ToDate.Value);

        var desc = !string.Equals(query.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy.ToLowerInvariant() switch
        {
            "amount" => desc ? q.OrderByDescending(t => t.Amount) : q.OrderBy(t => t.Amount),
            "transactiontype" => desc ? q.OrderByDescending(t => t.TransactionType) : q.OrderBy(t => t.TransactionType),
            _ => desc ? q.OrderByDescending(t => t.CreatedAt) : q.OrderBy(t => t.CreatedAt)
        };

        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(t => new TransactionDto(
                t.TransactionId, t.ReferenceNumber, t.TransactionType, t.Direction,
                t.Amount, t.BalanceBefore, t.BalanceAfter, t.Status, t.Description, t.CountryCode, t.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<TransactionDto>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task TransferAsync(int fromAccountId, TransferRequest request, Guid idempotencyKey, CancellationToken ct = default)
    {
        int toAccountId;
        if (request.ToAccountId.HasValue)
        {
            toAccountId = request.ToAccountId.Value;
        }
        else
        {
            var accNo = request.ToAccountNumber!.Trim();
            toAccountId = await db.Accounts.AsNoTracking()
                .Where(a => a.AccountNumber == accNo)
                .Select(a => a.AccountId)
                .FirstOrDefaultAsync(ct);
            if (toAccountId == 0) throw new NotFoundException("Recipient account not found.");
        }

        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@FromAccountId", fromAccountId);
        p.Add("@ToAccountId", toAccountId);
        p.Add("@Amount", request.Amount);
        p.Add("@Description", InputSanitizer.Clean(request.Description, 300));
        p.Add("@IdempotencyKey", idempotencyKey);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_TransferFunds_WithRetry", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
    }

    public Task<OperationResultDto> DepositAsync(int accountId, DepositWithdrawRequest request, Guid idempotencyKey, CancellationToken ct = default) =>
        PostSingleAsync(accountId, "Deposit", "Credit", request, idempotencyKey, "Deposit completed.", ct);

    public Task<OperationResultDto> WithdrawAsync(int accountId, DepositWithdrawRequest request, Guid idempotencyKey, CancellationToken ct = default) =>
        PostSingleAsync(accountId, "Withdrawal", "Debit", request, idempotencyKey, "Withdrawal completed.", ct);

    private async Task<OperationResultDto> PostSingleAsync(
        int accountId, string txnType, string direction, DepositWithdrawRequest request,
        Guid idempotencyKey, string successMessage, CancellationToken ct)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@AccountId", accountId);
        p.Add("@TransactionType", txnType);
        p.Add("@Direction", direction);
        p.Add("@Amount", request.Amount);
        p.Add("@Description", InputSanitizer.Clean(request.Description, 300) ?? txnType);
        p.Add("@IdempotencyKey", idempotencyKey);
        p.Add("@CountryCode", request.CountryCode.Trim().ToUpperInvariant());
        p.Add("@TransactionId", dbType: DbType.Int64, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_PostTransaction", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));

        return new OperationResultDto(p.Get<long>("@TransactionId"), successMessage);
    }
}
