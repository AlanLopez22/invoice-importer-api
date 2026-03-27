namespace InvoiceImporter.Features.Example.Create;

public class CreateExampleHandler() : ICommandHandler<CreateExampleCommand, Result<CreateExampleResponse>>
{
    public async Task<Result<CreateExampleResponse>> Handle(CreateExampleCommand command, CancellationToken cancellationToken = default)
    {
        // TODO: Replace with your entity and persistence logic.
        // var entity = new ExampleEntity { Name = command.Name };
        // db.Set<ExampleEntity>().Add(entity);
        // await db.SaveChangesAsync(cancellationToken);
        // return new CreateExampleResponse(entity.Id, entity.Name);

        await Task.CompletedTask;
        return new CreateExampleResponse(Guid.NewGuid(), command.Name);
    }
}
