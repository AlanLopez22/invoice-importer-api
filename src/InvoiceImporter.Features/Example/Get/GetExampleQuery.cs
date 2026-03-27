namespace InvoiceImporter.Features.Example.Get;

public record GetExampleQuery(Guid Id) : IQuery<Result<GetExampleResponse>>;
