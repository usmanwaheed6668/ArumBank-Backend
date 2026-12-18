using ArumBank.Application.DTOs.Banking;
using ArumBank.Application.DTOs.Reports;

namespace ArumBank.Application.Interfaces;

public interface IReceiptReportService
{
    Task<PagedResult<EReceiptDto>> GetReceiptsAsync(int accountId, int page, int pageSize, CancellationToken ct = default);
    Task<EReceiptDto> GetReceiptAsync(int accountId, long receiptId, CancellationToken ct = default);
    Task<PdfFileResult> GetReceiptPdfAsync(int accountId, long receiptId, CancellationToken ct = default);
    Task<PdfFileResult> GenerateStatementPdfAsync(int customerId, int accountId, DateOnly fromDate, DateOnly toDate, CancellationToken ct = default);
}
