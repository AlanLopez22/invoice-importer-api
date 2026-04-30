using System.Xml;
using InvoiceImporter.Data;
using InvoiceImporter.Domain.Clients;
using InvoiceImporter.Domain.Enums;
using InvoiceImporter.Domain.Invoices;
using InvoiceImporter.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InvoiceImporter.Features.Invoices.Import;

public partial class ImportInvoiceHandler(
    ApplicationDbContext dbContext,
    IStorageService storageService,
    ILogger<ImportInvoiceHandler> logger) : ICommandHandler<ImportInvoiceCommand, Result<ImportInvoiceResponse>>
{
    public async Task<Result<ImportInvoiceResponse>> Handle(
        ImportInvoiceCommand command,
        CancellationToken cancellationToken = default)
    {
        // 1. Parse XML — also validates voucher type and payment scheme codes
        CfdiInvoiceData data;
        VoucherType voucherType;
        PaymentScheme paymentScheme;

        try
        {
            data = CfdiXmlParser.Parse(command.XmlContent);
            voucherType = ParseVoucherType(data.VoucherTypeCode);
            paymentScheme = ParsePaymentScheme(data.PaymentSchemeCode);
            XmlParsed(data.FolioFiscal, data.CfdiVersion);
        }
        catch (Exception ex) when (ex is XmlException or InvalidOperationException or FormatException or ArgumentException)
        {
            XmlParseFailed(ex);
            return Error.Validation($"Invalid CFDI XML: {ex.Message}");
        }

        // 2. Reject duplicate imports
        var exists = await dbContext.Invoices
            .AnyAsync(i => i.FolioFiscal == data.FolioFiscal, cancellationToken);

        if (exists)
        {
            DuplicateInvoice(data.FolioFiscal);
            return Error.Conflict($"Invoice '{data.FolioFiscal}' has already been imported.");
        }

        // 3. Upsert client by RFC
        var client = await dbContext.Clients
            .FirstOrDefaultAsync(c => c.TaxId == data.ReceiverTaxId, cancellationToken);

        if (client is null)
        {
            client = new Client(
                data.ReceiverTaxId,
                data.ReceiverName,
                data.ReceiverTaxRegime,
                data.ReceiverPostalCode);

            dbContext.Clients.Add(client);
            ClientCreated(data.ReceiverTaxId, data.ReceiverName);
        }
        else
        {
            client.UpdateFromXml(data.ReceiverName, data.ReceiverTaxRegime, data.ReceiverPostalCode);
            ClientUpdated(data.ReceiverTaxId);
        }

        // 4. Create invoice — client.Id is already set (Guid generated in constructor)
        var invoice = new Invoice(
            folioFiscal: data.FolioFiscal,
            cfdiVersion: data.CfdiVersion,
            issuedAt: data.IssuedAt,
            stampedAt: data.StampedAt,
            subTotal: data.SubTotal,
            total: data.Total,
            currency: data.Currency,
            voucherType: voucherType,
            paymentMethod: data.PaymentMethod,
            paymentScheme: paymentScheme,
            issuePostalCode: data.IssuePostalCode,
            cfdiUsage: data.CfdiUsage,
            clientId: client.Id);

        dbContext.Invoices.Add(invoice);

        // 5. Upload original XML to storage
        var storageKey = $"invoices/{data.IssuedAt:yyyy/MM}/{data.FolioFiscal}.xml";
        using var stream = new MemoryStream(command.XmlContent);
        await storageService.UploadAsync(storageKey, stream, "application/xml", cancellationToken);
        invoice.SetXmlStorageKey(storageKey);

        await dbContext.SaveChangesAsync(cancellationToken);

        InvoiceImported(data.FolioFiscal, client.Id, storageKey);

        return new ImportInvoiceResponse(
            Id: invoice.Id,
            FolioFiscal: invoice.FolioFiscal,
            IssuedAt: invoice.IssuedAt,
            StampedAt: invoice.StampedAt,
            SubTotal: invoice.SubTotal,
            Total: invoice.Total,
            Currency: invoice.Currency,
            VoucherType: voucherType.ToString(),
            ClientId: client.Id,
            ClientName: client.Name);
    }

    private static VoucherType ParseVoucherType(string code) => code switch
    {
        "I" => VoucherType.Income,
        "E" => VoucherType.Expense,
        "T" => VoucherType.Transfer,
        "N" => VoucherType.Payroll,
        "P" => VoucherType.Payment,
        _ => throw new ArgumentException($"Unknown voucher type: '{code}'.")
    };

    private static PaymentScheme ParsePaymentScheme(string code) => code switch
    {
        "PUE" => PaymentScheme.SinglePayment,
        "PPD" => PaymentScheme.DeferredPayment,
        _ => throw new ArgumentException($"Unknown payment scheme: '{code}'.")
    };

    [LoggerMessage(Level = LogLevel.Debug, Message = "CFDI XML parsed: FolioFiscal={FolioFiscal}, Version={CfdiVersion}")]
    private partial void XmlParsed(Guid folioFiscal, string cfdiVersion);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to parse CFDI XML")]
    private partial void XmlParseFailed(Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Duplicate import rejected: FolioFiscal={FolioFiscal}")]
    private partial void DuplicateInvoice(Guid folioFiscal);

    [LoggerMessage(Level = LogLevel.Debug, Message = "New client created: TaxId={TaxId}, Name={ClientName}")]
    private partial void ClientCreated(string taxId, string clientName);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Existing client updated from XML: TaxId={TaxId}")]
    private partial void ClientUpdated(string taxId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Invoice imported: FolioFiscal={FolioFiscal}, ClientId={ClientId}, StorageKey={StorageKey}")]
    private partial void InvoiceImported(Guid folioFiscal, Guid clientId, string storageKey);
}
