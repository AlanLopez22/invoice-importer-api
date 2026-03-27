using InvoiceImporter.Features.Example.Create;
using InvoiceImporter.Features.Example.GetExample;

namespace InvoiceImporter.Features.Example;

public class ExampleEndpoints : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("api/v{version:apiVersion}/examples")
            .RequireAuthorization();

        group.MapGet("{id:guid}",
            [EndpointSummary("Get an example by ID")]
            [EndpointDescription("Returns the example entity matching the provided GUID.")]
            async (Guid id, IDispatcher dispatcher) =>
            {
                var result = await dispatcher.Query(new GetExampleQuery(id));
                return result.ToMinimalApiResult();
            })
            .WithName("GetExample")
            .WithTags("Examples");

        group.MapPost("",
            [EndpointSummary("Create a new example")]
            [EndpointDescription("Creates and persists a new example entity.")]
            async (CreateExampleCommand command, IDispatcher dispatcher) =>
            {
                var result = await dispatcher.Send(command);
                return result.ToMinimalApiResult();
            })
            .WithName("CreateExample")
            .WithTags("Examples");
    }
}
