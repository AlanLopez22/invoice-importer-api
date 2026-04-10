namespace InvoiceImporter.Features.Invoices.GetById;

public record GetInvoiceByIdResponse(
    Guid Id,
    Guid FolioFiscal,
    string CfdiVersion,
    DateTime IssuedAt,
    DateTime StampedAt,
    decimal SubTotal,
    decimal Total,
    string Currency,
    string VoucherType,
    string PaymentMethod,
    string PaymentScheme,
    string IssuePostalCode,
    string CfdiUsage,
    string? XmlStorageKey,
    string? PdfStorageKey,
    InvoiceClientDetail Client);

public record InvoiceClientDetail(
    Guid Id,
    string TaxId,
    string Name,
    string TaxRegime,
    string PostalCode,
    string? Email,
    string? Phone);
