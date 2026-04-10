using System.Diagnostics.CodeAnalysis;

namespace InvoiceImporter.Features.Invoices.Import;

public record ImportInvoiceCommand(
    [SuppressMessage("Performance", "CA1819:PropertiesShouldNotReturnArrays", Justification = "byte[] is intentional for XML content in a command DTO.")]
    byte[] XmlContent,
    string FileName) : ICommand<Result<ImportInvoiceResponse>>;
