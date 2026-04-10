using InvoiceImporter.Features.Clients.GetById;
using InvoiceImporter.Features.Clients.List;
using InvoiceImporter.Features.Clients.UpdateContact;

namespace InvoiceImporter.Features.Clients;

public class ClientEndpoints : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("api/v{version:apiVersion}/clients")
            .RequireAuthorization();

        group.MapGet("",
            [EndpointSummary("List clients")]
            [EndpointDescription("Returns a paginated list of clients with their invoice count. Supports search by name or RFC.")]
            async ([AsParameters] GetClientsQuery query, IDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher.Query(query, ct);
                return result.ToMinimalApiResult();
            })
            .WithName("GetClients")
            .WithTags("Clients");

        group.MapGet("{id:guid}",
            [EndpointSummary("Get client by ID")]
            [EndpointDescription("Returns full client detail including address and last 10 invoices.")]
            async (Guid id, IDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher.Query(new GetClientByIdQuery(id), ct);
                return result.ToMinimalApiResult();
            })
            .WithName("GetClientById")
            .WithTags("Clients");

        group.MapPut("{id:guid}/contact",
            [EndpointSummary("Update client contact info")]
            [EndpointDescription("Updates email, phone and address for the specified client.")]
            async (Guid id, UpdateClientContactRequest request, IDispatcher dispatcher, CancellationToken ct) =>
            {
                var result = await dispatcher.Send(
                    new UpdateClientContactCommand(id, request.Email, request.Phone, request.Address), ct);
                return result.ToMinimalApiResult();
            })
            .WithName("UpdateClientContact")
            .WithTags("Clients");
    }
}

public record UpdateClientContactRequest(
    string? Email,
    string? Phone,
    UpdateAddressRequest? Address);
