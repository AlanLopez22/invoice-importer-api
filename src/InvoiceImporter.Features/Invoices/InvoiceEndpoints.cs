using InvoiceImporter.Features.Invoices.GeneratePdf;
using InvoiceImporter.Features.Invoices.GetById;
using InvoiceImporter.Features.Invoices.Import;
using InvoiceImporter.Features.Invoices.List;

namespace InvoiceImporter.Features.Invoices;

public class InvoiceEndpoints : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("api/v{version:apiVersion}/invoices")
            .RequireAuthorization();

        group.MapGet("",
            [EndpointSummary("List invoices")]
            [EndpointDescription("Returns a paginated list of invoices. Supports filtering by date range, voucher type and client, and sorting via orderBy.")]
            async ([AsParameters] GetInvoicesQuery query, IDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher.Query(query, ct);
                return result.ToMinimalApiResult();
            })
            .WithName("GetInvoices")
            .WithTags("Invoices");

        group.MapGet("{id:guid}",
            [EndpointSummary("Get invoice by ID")]
            [EndpointDescription("Returns full invoice detail including client information.")]
            async (Guid id, IDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher.Query(new GetInvoiceByIdQuery(id), ct);
                return result.ToMinimalApiResult();
            })
            .WithName("GetInvoiceById")
            .WithTags("Invoices");

        group.MapPost("{id:guid}/pdf",
            [EndpointSummary("Generate invoice PDF")]
            [EndpointDescription("Generates a CFDI 4.0 print representation (PDF) from the stored XML and uploads it to storage.")]
            async (Guid id, IDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher.Send(new GenerateInvoicePdfCommand(id), ct);
                return result.ToMinimalApiResult();
            })
            .WithName("GenerateInvoicePdf")
            .WithTags("Invoices");

        group.MapPost("import",
            [EndpointSummary("Import a CFDI invoice")]
            [EndpointDescription("Parses a CFDI 4.0 XML file, upserts the client, stores the XML and returns the created invoice.")]
            async (IFormFile file, IDispatcher dispatcher, CancellationToken ct) =>
            {
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms, ct);
                var result = await dispatcher.Send(new ImportInvoiceCommand(ms.ToArray(), file.FileName), ct);
                return result.ToMinimalApiResult();
            })
            .WithName("ImportInvoice")
            .WithTags("Invoices")
            .DisableAntiforgery();
    }
}
