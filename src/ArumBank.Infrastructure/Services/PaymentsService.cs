using System.Data;
using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.Interfaces;
using ArumBank.Domain.Interfaces;
using ArumBank.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace ArumBank.Infrastructure.Services;

public sealed class PaymentsService(BankingDbContext db, ISqlConnectionFactory sqlFactory) : IPaymentsService
{
    public async Task<IReadOnlyList<BillDto>> GetUnpaidBillsAsync(string? consumerNumber, int? billerId, CancellationToken ct = default)
    {
        var q = from b in db.Bills.AsNoTracking()
                join br in db.Billers.AsNoTracking() on b.BillerId equals br.BillerId
                where b.BillStatus != "Paid"
                select new { b, br };

        if (!string.IsNullOrWhiteSpace(consumerNumber))
        {
            var cn = consumerNumber.Trim();
            q = q.Where(x => x.b.ConsumerNumber == cn);
        }
        if (billerId.HasValue)
            q = q.Where(x => x.b.BillerId == billerId.Value);

        return await q.OrderBy(x => x.b.DueDate).Take(50)
            .Select(x => new BillDto(
                x.b.BillId, x.b.BillerId, x.br.BillerName, x.br.Category,
                x.b.ConsumerNumber, x.b.ConsumerName, x.b.BillingMonth,
                x.b.DueDate, x.b.AmountDue, x.b.BillStatus))
            .ToListAsync(ct);
    }

    public async Task<OperationResultDto> PayBillAsync(int accountId, PayBillRequest request, Guid idempotencyKey, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@AccountId", accountId);
        p.Add("@BillId", request.BillId);
        p.Add("@IdempotencyKey", idempotencyKey);
        p.Add("@TransactionId", dbType: DbType.Int64, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_PayBill", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));

        return new OperationResultDto(p.Get<long>("@TransactionId"), "Bill paid successfully.");
    }

    public async Task<PagedResult<MobileTopUpDto>> GetTopUpsAsync(int accountId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var q = from m in db.MobileTopUps.AsNoTracking()
                join op in db.TelecomOperators.AsNoTracking() on m.OperatorId equals op.OperatorId
                where m.AccountId == accountId
                orderby m.CreatedAt descending
                select new MobileTopUpDto(m.TopUpId, m.OperatorId, op.OperatorName, m.MobileNumber, m.Amount, m.TransactionId, m.Status, m.CreatedAt);

        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<MobileTopUpDto>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<OperationResultDto> TopUpAsync(int accountId, MobileTopUpRequest request, Guid idempotencyKey, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@AccountId", accountId);
        p.Add("@OperatorId", request.OperatorId);
        p.Add("@MobileNumber", request.MobileNumber.Trim());
        p.Add("@Amount", request.Amount);
        p.Add("@IdempotencyKey", idempotencyKey);
        p.Add("@TransactionId", dbType: DbType.Int64, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_MobileTopUp", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));

        return new OperationResultDto(p.Get<long>("@TransactionId"), "Mobile top-up completed.");
    }

    public async Task<IReadOnlyList<DonationDto>> GetDonationsAsync(int accountId, CancellationToken ct = default) =>
        await (from d in db.Donations.AsNoTracking()
               join c in db.Charities.AsNoTracking() on d.CharityId equals c.CharityId
               where d.AccountId == accountId
               orderby d.DonatedAt descending
               select new DonationDto(d.DonationId, d.CharityId, c.CharityName, d.Amount, d.TransactionId, d.DonatedAt))
            .ToListAsync(ct);

    public async Task<OperationResultDto> DonateAsync(int accountId, DonateRequest request, Guid idempotencyKey, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@AccountId", accountId);
        p.Add("@CharityId", request.CharityId);
        p.Add("@Amount", request.Amount);
        p.Add("@IdempotencyKey", idempotencyKey);
        p.Add("@TransactionId", dbType: DbType.Int64, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_Donate", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));

        return new OperationResultDto(p.Get<long>("@TransactionId"), "Donation completed.");
    }

    public async Task<IReadOnlyList<FundInvestmentDto>> GetInvestmentsAsync(int accountId, CancellationToken ct = default) =>
        await (from f in db.FundInvestments.AsNoTracking()
               join m in db.MutualFunds.AsNoTracking() on f.FundId equals m.FundId
               where f.AccountId == accountId
               orderby f.InvestedAt descending
               select new FundInvestmentDto(f.InvestmentId, f.FundId, m.FundName, f.UnitsPurchased, f.UnitPriceAtPurchase, f.TotalAmount, f.TransactionId, f.Status, f.InvestedAt))
            .ToListAsync(ct);

    public async Task<OperationResultDto> InvestAsync(int accountId, InvestRequest request, Guid idempotencyKey, CancellationToken ct = default)
    {
        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var p = new DynamicParameters();
        p.Add("@AccountId", accountId);
        p.Add("@FundId", request.FundId);
        p.Add("@Amount", request.Amount);
        p.Add("@IdempotencyKey", idempotencyKey);
        p.Add("@TransactionId", dbType: DbType.Int64, direction: ParameterDirection.Output);

        await conn.ExecuteAsync(new CommandDefinition(
            "dbo.usp_InvestInFund", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));

        return new OperationResultDto(p.Get<long>("@TransactionId"), "Mutual fund investment completed.");
    }
}
