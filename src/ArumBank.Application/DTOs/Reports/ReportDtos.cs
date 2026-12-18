using ArumBank.Application.DTOs.Banking;

namespace ArumBank.Application.DTOs.Reports;

public sealed record EReceiptDto(
    long ReceiptId,
    string ReceiptNumber,
    long TransactionId,
    int AccountId,
    string ReceiptType,
    string? RecipientSummary,
    string? StoragePath,
    DateTime GeneratedAt,
    decimal? Amount,
    string? ReferenceNumber,
    string? Direction);

public sealed record PdfFileResult(byte[] Content, string FileName, string ContentType = "application/pdf");

public sealed record StatementRowDto(
    long TransactionId,
    string ReferenceNumber,
    DateTime CreatedAt,
    string TransactionType,
    string Direction,
    decimal Amount,
    decimal BalanceAfter,
    string? Description);
