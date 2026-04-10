using InvoiceImporter.Features.Invoices.Import;

namespace InvoiceImporter.Features.Invoices;

public class InvoiceEndpoints : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("api/v{version:apiVersion}/invoices")
            .RequireAuthorization();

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
