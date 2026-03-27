namespace InvoiceImporter.Features.Example.GetExample;

public record GetExampleQuery(Guid Id) : IQuery<Result<GetExampleResponse>>;
