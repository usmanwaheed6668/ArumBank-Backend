using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.DTOs.Reports;
using ArumBank.Application.Interfaces;
using ArumBank.Domain.Entities;
using ArumBank.Domain.Exceptions;
using ArumBank.Domain.Interfaces;
using ArumBank.Infrastructure.Persistence;
using Dapper;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ArumBank.Infrastructure.Services;

public sealed class QuestPdfReceiptReportService(BankingDbContext db, ISqlConnectionFactory sqlFactory)
    : IReceiptReportService
{
    public async Task<PagedResult<EReceiptDto>> GetReceiptsAsync(int accountId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var q = from r in db.EReceipts.AsNoTracking()
                join t in db.Transactions.AsNoTracking() on r.TransactionId equals t.TransactionId
                where r.AccountId == accountId
                orderby r.GeneratedAt descending
                select new EReceiptDto(
                    r.ReceiptId, r.ReceiptNumber, r.TransactionId, r.AccountId,
                    r.ReceiptType, r.RecipientSummary, r.StoragePath, r.GeneratedAt,
                    t.Amount, t.ReferenceNumber, t.Direction);

        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<EReceiptDto>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<EReceiptDto> GetReceiptAsync(int accountId, long receiptId, CancellationToken ct = default)
    {
        var dto = await (
            from r in db.EReceipts.AsNoTracking()
            join t in db.Transactions.AsNoTracking() on r.TransactionId equals t.TransactionId
            where r.ReceiptId == receiptId
            select new EReceiptDto(
                r.ReceiptId, r.ReceiptNumber, r.TransactionId, r.AccountId,
                r.ReceiptType, r.RecipientSummary, r.StoragePath, r.GeneratedAt,
                t.Amount, t.ReferenceNumber, t.Direction)
        ).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("E-Receipt not found.");

        if (dto.AccountId != accountId)
            throw new ForbiddenException("You do not have permission to access this receipt.");

        return dto;
    }

    public async Task<PdfFileResult> GetReceiptPdfAsync(int accountId, long receiptId, CancellationToken ct = default)
    {
        var receipt = await GetReceiptAsync(accountId, receiptId, ct);

        var accountInfo = await (
            from a in db.Accounts.AsNoTracking()
            join c in db.Customers.AsNoTracking() on a.CustomerId equals c.CustomerId
            join t in db.AccountTypes.AsNoTracking() on a.AccountTypeId equals t.AccountTypeId
            where a.AccountId == accountId
            select new { c.FullName, a.AccountNumber, a.IBAN, t.TypeName }
        ).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Account not found.");

        var bytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("ARUM BANK").FontSize(18).Bold().FontColor(Colors.Teal.Darken3);
                        row.ConstantItem(120).AlignRight().Text("E-RECEIPT").FontSize(12).Bold().FontColor(Colors.Grey.Darken2);
                    });
                    col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Teal.Darken2);
                });

                page.Content().PaddingVertical(14).Column(col =>
                {
                    col.Spacing(6);
                    void Row(string label, string val)
                    {
                        col.Item().Row(r =>
                        {
                            r.ConstantItem(130).Text(label).SemiBold().FontColor(Colors.Grey.Darken2);
                            r.RelativeItem().Text(val);
                        });
                    }

                    Row("Receipt Number:", receipt.ReceiptNumber);
                    Row("Reference Number:", receipt.ReferenceNumber ?? "-");
                    Row("Receipt Type:", receipt.ReceiptType);
                    Row("Direction:", receipt.Direction ?? "-");
                    Row("Amount:", $"PKR {receipt.Amount:N2}");
                    Row("Account Holder:", accountInfo.FullName);
                    Row("Account Number:", accountInfo.AccountNumber);
                    Row("IBAN:", accountInfo.IBAN);
                    Row("Account Type:", accountInfo.TypeName);
                    Row("Details:", receipt.RecipientSummary ?? "-");
                    Row("Generated At (UTC):", receipt.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss"));
                });

                page.Footer().AlignCenter().Text("ARUM Bank Digital Banking — System Generated E-Receipt")
                    .FontSize(8).FontColor(Colors.Grey.Medium);
            });
        }).GeneratePdf();

        return new PdfFileResult(bytes, $"receipt-{receipt.ReceiptNumber}.pdf");
    }

    public async Task<PdfFileResult> GenerateStatementPdfAsync(
        int customerId, int accountId, DateOnly fromDate, DateOnly toDate, CancellationToken ct = default)
    {
        if (toDate < fromDate)
            throw new BusinessRuleException("toDate must be greater than or equal to fromDate.");

        var accountInfo = await (
            from a in db.Accounts.AsNoTracking()
            join c in db.Customers.AsNoTracking() on a.CustomerId equals c.CustomerId
            join t in db.AccountTypes.AsNoTracking() on a.AccountTypeId equals t.AccountTypeId
            where a.AccountId == accountId && a.CustomerId == customerId
            select new { c.FullName, c.CNICNumber, a.AccountNumber, a.IBAN, a.Balance, t.TypeName }
        ).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Account not found.");

        using var conn = await sqlFactory.CreateOpenConnectionAsync(ct);
        var rows = (await conn.QueryAsync<StatementRowDto>(new CommandDefinition(
            "SELECT TransactionId, ReferenceNumber, CreatedAt, TransactionType, Direction, Amount, BalanceAfter, Description " +
            "FROM dbo.fn_GetStatement(@AccountId, @From, @To) ORDER BY CreatedAt ASC",
            new
            {
                AccountId = accountId,
                From = fromDate.ToDateTime(TimeOnly.MinValue),
                To = toDate.ToDateTime(TimeOnly.MinValue)
            },
            cancellationToken: ct))).ToList();

        var totalCredit = rows.Where(r => r.Direction == "Credit").Sum(r => r.Amount);
        var totalDebit = rows.Where(r => r.Direction == "Debit").Sum(r => r.Amount);

        var bytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontSize(9).FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("ARUM BANK").FontSize(20).Bold().FontColor(Colors.Teal.Darken3);
                            c.Item().Text("Account E-Statement").FontSize(11).SemiBold().FontColor(Colors.Grey.Darken2);
                        });
                        row.ConstantItem(180).AlignRight().Column(c =>
                        {
                            c.Item().Text($"Period: {fromDate:yyyy-MM-dd} to {toDate:yyyy-MM-dd}");
                            c.Item().Text($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC").FontSize(8);
                        });
                    });
                    col.Item().PaddingTop(6).LineHorizontal(1.2f).LineColor(Colors.Teal.Darken2);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(8);

                    col.Item().Background(Colors.Grey.Lighten4).Padding(8).Row(r =>
                    {
                        r.RelativeItem().Column(c =>
                        {
                            c.Item().Text($"Account Holder: {accountInfo.FullName}").SemiBold();
                            c.Item().Text($"Account No: {accountInfo.AccountNumber}  |  Type: {accountInfo.TypeName}");
                            c.Item().Text($"IBAN: {accountInfo.IBAN}");
                        });
                        r.ConstantItem(190).AlignRight().Column(c =>
                        {
                            c.Item().Text($"Current Balance: PKR {accountInfo.Balance:N2}").Bold().FontColor(Colors.Teal.Darken3);
                            c.Item().Text($"Total Credits: PKR {totalCredit:N2}");
                            c.Item().Text($"Total Debits: PKR {totalDebit:N2}");
                        });
                    });

                    if (rows.Count == 0)
                    {
                        col.Item().PaddingTop(20).AlignCenter().Text("No completed transactions found in this date range.")
                            .Italic().FontColor(Colors.Grey.Darken1);
                    }
                    else
                    {
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(72);  // Date
                                columns.ConstantColumn(95);  // Ref
                                columns.ConstantColumn(70);  // Type
                                columns.RelativeColumn();    // Description
                                columns.ConstantColumn(72);  // Amount
                                columns.ConstantColumn(72);  // Balance
                            });

                            table.Header(header =>
                            {
                                static IContainer HeaderCell(IContainer c) =>
                                    c.Background(Colors.Teal.Darken3).Padding(5);

                                header.Cell().Element(HeaderCell).Text("Date (UTC)").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).Text("Reference").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).Text("Type").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).Text("Description").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).AlignRight().Text("Amount").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).AlignRight().Text("Balance").FontColor(Colors.White).SemiBold();
                            });

                            foreach (var row in rows)
                            {
                                static IContainer BodyCell(IContainer c) =>
                                    c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4);

                                var sign = row.Direction == "Debit" ? "-" : "+";
                                table.Cell().Element(BodyCell).Text(row.CreatedAt.ToString("yyyy-MM-dd"));
                                table.Cell().Element(BodyCell).Text(row.ReferenceNumber).FontSize(8);
                                table.Cell().Element(BodyCell).Text(row.TransactionType);
                                table.Cell().Element(BodyCell).Text(row.Description ?? "-");
                                table.Cell().Element(BodyCell).AlignRight().Text($"{sign}{row.Amount:N2}");
                                table.Cell().Element(BodyCell).AlignRight().Text($"{row.BalanceAfter:N2}");
                            }
                        });
                    }
                });

                page.Footer().AlignCenter().Text(txt =>
                {
                    txt.Span("ARUM Bank — Page ");
                    txt.CurrentPageNumber();
                    txt.Span(" of ");
                    txt.TotalPages();
                });
            });
        }).GeneratePdf();

        db.ReportLogs.Add(new ReportLog(customerId, accountId, "CustomRange", fromDate, toDate));
        await db.SaveChangesAsync(ct);

        return new PdfFileResult(bytes, $"statement-{accountInfo.AccountNumber}-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.pdf");
    }
}
