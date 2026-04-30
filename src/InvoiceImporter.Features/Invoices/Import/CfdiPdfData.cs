namespace InvoiceImporter.Features.Invoices.Import;

internal sealed record CfdiPdfData(
    // Comprobante attributes
    string CfdiVersion,
    string? Serie,
    string? Folio,
    DateTime IssuedAt,
    string PaymentMethodCode,
    string NoCertificado,
    decimal SubTotal,
    decimal? Discount,
    string Currency,
    decimal? ExchangeRate,
    decimal Total,
    string VoucherTypeCode,
    string ExportCode,
    string PaymentSchemeCode,
    string IssuePostalCode,
    string CfdiSeal,
    // Issuer
    string IssuerTaxId,
    string IssuerName,
    string IssuerTaxRegimeCode,
    // Receiver
    string ReceiverTaxId,
    string ReceiverName,
    string ReceiverPostalCode,
    string ReceiverTaxRegimeCode,
    string CfdiUsageCode,
    // Line items
    IReadOnlyList<CfdiLineItem> LineItems,
    // Invoice-level taxes
    decimal? TotalTransferredTaxes,
    decimal? TotalWithheldTaxes,
    IReadOnlyList<CfdiInvoiceTax> InvoiceTaxes,
    // Timbre
    Guid FolioFiscal,
    DateTime StampedAt,
    string CertifierTaxId,
    string CertifierCertNo,
    string CfdiSealInTimbre,
    string SatSeal);

internal sealed record CfdiLineItem(
    string ProductServiceCode,
    string? ItemNumber,
    decimal Quantity,
    string UnitCode,
    string? Unit,
    string Description,
    decimal UnitValue,
    decimal Amount,
    decimal? Discount,
    string TaxObjectCode,
    IReadOnlyList<CfdiItemTax> Taxes);

internal sealed record CfdiItemTax(
    bool IsTransfer,
    decimal Base,
    string TaxCode,
    string TaxFactor,
    decimal? Rate,
    decimal? Amount);

internal sealed record CfdiInvoiceTax(
    bool IsTransfer,
    decimal? Base,
    string TaxCode,
    string TaxFactor,
    decimal? Rate,
    decimal? Amount);
