namespace InvoiceImporter.Features.Invoices.GeneratePdf;

public record GenerateInvoicePdfCommand(Guid Id) : ICommand<Result<GenerateInvoicePdfResponse>>;
