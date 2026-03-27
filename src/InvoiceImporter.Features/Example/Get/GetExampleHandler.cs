namespace InvoiceImporter.Features.Example.GetExample;

public class GetExampleHandler() : IQueryHandler<GetExampleQuery, Result<GetExampleResponse>>
{
    public async Task<Result<GetExampleResponse>> Handle(GetExampleQuery query, CancellationToken cancellationToken = default)
    {
        // TODO: Replace with your entity retrieval logic.
        // var entity = await db.Set<ExampleEntity>().FindAsync([query.Id], cancellationToken);
        // if (entity is null) return Error.NotFound($"Example '{query.Id}' was not found.");
        // return new GetExampleResponse(entity.Id, entity.Name);

        await Task.CompletedTask;
        return new GetExampleResponse(query.Id, "Example");
    }
}
