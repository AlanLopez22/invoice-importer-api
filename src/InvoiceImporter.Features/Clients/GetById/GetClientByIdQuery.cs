namespace InvoiceImporter.Features.Clients.GetById;

public record GetClientByIdQuery(Guid Id) : IQuery<Result<GetClientByIdResponse>>;
