using InvoiceImporter.Features.Invoices.Download;
using InvoiceImporter.Features.Invoices.GeneratePdf;
using InvoiceImporter.Features.Invoices.GetById;
using InvoiceImporter.Features.Invoices.Import;
using InvoiceImporter.Features.Invoices.List;
using InvoiceImporter.Features.Invoices.Send;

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

        group.MapGet("{id:guid}/download/xml",
            [EndpointSummary("Download invoice XML")]
            [EndpointDescription("Streams the original CFDI 4.0 XML file stored for this invoice.")]
            async (Guid id, IDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher.Query(
                    new DownloadInvoiceFileQuery(id, InvoiceFileType.Xml), ct);

                return result.IsSuccess
                    ? Results.File(result.Value!.Content, result.Value.ContentType,
                        result.Value.FileName)
                    : ((Result)result).ToMinimalApiResult();
            })
            .WithName("DownloadInvoiceXml")
            .WithTags("Invoices")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("{id:guid}/download/pdf",
            [EndpointSummary("Download invoice PDF")]
            [EndpointDescription("Streams the generated CFDI PDF for this invoice. Generate it first via POST /{id}/pdf.")]
            async (Guid id, IDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher.Query(
                    new DownloadInvoiceFileQuery(id, InvoiceFileType.Pdf), ct);

                return result.IsSuccess
                    ? Results.File(result.Value!.Content, result.Value.ContentType,
                        result.Value.FileName)
                    : ((Result)result).ToMinimalApiResult();
            })
            .WithName("DownloadInvoicePdf")
            .WithTags("Invoices")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("{id:guid}/send",
            [EndpointSummary("Send invoice by email")]
            [EndpointDescription("Emails the CFDI invoice to the specified recipient with XML and/or PDF attachments.")]
            async (Guid id, SendInvoiceRequest request, IDispatcher dispatcher, CancellationToken ct) =>
            {
                var command = new SendInvoiceCommand(
                    id,
                    request.RecipientEmail,
                    request.AttachXml,
                    request.AttachPdf);
                var result = await dispatcher.Send(command, ct);
                return result.ToMinimalApiResult();
            })
            .WithName("SendInvoice")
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
