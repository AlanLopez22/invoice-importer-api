using InvoiceImporter.Domain.Clients;
using InvoiceImporter.Domain.Enums;

namespace InvoiceImporter.Domain.Invoices;

public sealed class Invoice : AuditableEntity
{
    private Invoice() { } // EF Core

    public Invoice(
        Guid folioFiscal,
        string cfdiVersion,
        DateTime issuedAt,
        DateTime stampedAt,
        decimal subTotal,
        decimal total,
        string currency,
        VoucherType voucherType,
        string paymentMethod,
        PaymentScheme paymentScheme,
        string issuePostalCode,
        string cfdiUsage,
        Guid clientId)
    {
        FolioFiscal = folioFiscal;
        CfdiVersion = cfdiVersion;
        IssuedAt = issuedAt;
        StampedAt = stampedAt;
        SubTotal = subTotal;
        Total = total;
        Currency = currency;
        VoucherType = voucherType;
        PaymentMethod = paymentMethod;
        PaymentScheme = paymentScheme;
        IssuePostalCode = issuePostalCode;
        CfdiUsage = cfdiUsage;
        ClientId = clientId;
    }

    public Guid FolioFiscal { get; private set; }
    public string CfdiVersion { get; private set; } = string.Empty;
    public DateTime IssuedAt { get; private set; }
    public DateTime StampedAt { get; private set; }
    public decimal SubTotal { get; private set; }
    public decimal Total { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public VoucherType VoucherType { get; private set; }
    public string PaymentMethod { get; private set; } = string.Empty;
    public PaymentScheme PaymentScheme { get; private set; }
    public string IssuePostalCode { get; private set; } = string.Empty;
    public string CfdiUsage { get; private set; } = string.Empty;
    public string? XmlStorageKey { get; private set; }
    public string? PdfStorageKey { get; private set; }
    public Guid ClientId { get; private set; }
    public Client Client { get; private set; } = null!;

    public void SetXmlStorageKey(string key) => XmlStorageKey = key;
    public void SetPdfStorageKey(string key) => PdfStorageKey = key;
}
