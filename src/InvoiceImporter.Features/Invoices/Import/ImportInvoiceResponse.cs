namespace InvoiceImporter.Features.Invoices.Import;

public record ImportInvoiceResponse(
    Guid Id,
    Guid FolioFiscal,
    DateTime IssuedAt,
    DateTime StampedAt,
    decimal SubTotal,
    decimal Total,
    string Currency,
    string VoucherType,
    Guid ClientId,
    string ClientName,
    string? XmlStorageKey);
