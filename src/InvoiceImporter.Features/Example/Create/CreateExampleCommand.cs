namespace InvoiceImporter.Features.Example.Create;

public record CreateExampleCommand(string Name) : ICommand<Result<CreateExampleResponse>>;
