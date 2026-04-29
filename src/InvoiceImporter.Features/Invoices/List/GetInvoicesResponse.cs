namespace InvoiceImporter.Features.Invoices.List;

public record GetInvoicesResponse(
    IReadOnlyList<InvoiceListItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

public record InvoiceListItem(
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
    string ClientTaxId,
    string? ClientEmail,
    bool HasPdf);
