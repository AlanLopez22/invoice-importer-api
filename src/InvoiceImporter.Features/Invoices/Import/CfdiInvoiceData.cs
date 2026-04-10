namespace InvoiceImporter.Features.Invoices.Import;

internal sealed record CfdiInvoiceData(
    string CfdiVersion,
    DateTime IssuedAt,
    string PaymentMethod,
    string PaymentSchemeCode,
    decimal SubTotal,
    decimal Total,
    string Currency,
    string VoucherTypeCode,
    string IssuePostalCode,
    string ReceiverTaxId,
    string ReceiverName,
    string ReceiverPostalCode,
    string ReceiverTaxRegime,
    string CfdiUsage,
    Guid FolioFiscal,
    DateTime StampedAt);
