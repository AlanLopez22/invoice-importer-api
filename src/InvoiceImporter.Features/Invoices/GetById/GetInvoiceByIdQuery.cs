namespace InvoiceImporter.Features.Invoices.GetById;

public record GetInvoiceByIdQuery(Guid Id) : IQuery<Result<GetInvoiceByIdResponse>>;
