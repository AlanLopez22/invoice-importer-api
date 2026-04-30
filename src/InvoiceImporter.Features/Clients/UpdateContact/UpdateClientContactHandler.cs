using InvoiceImporter.Data;
using InvoiceImporter.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InvoiceImporter.Features.Clients.UpdateContact;

public partial class UpdateClientContactHandler(
    ApplicationDbContext dbContext,
    ILogger<UpdateClientContactHandler> logger)
    : ICommandHandler<UpdateClientContactCommand, Result<UpdateClientContactResponse>>
{
    public async Task<Result<UpdateClientContactResponse>> Handle(
        UpdateClientContactCommand command,
        CancellationToken cancellationToken = default)
    {
        var client = await dbContext.Clients
            .FirstOrDefaultAsync(c => c.Id == command.Id, cancellationToken);

        if (client is null)
        {
            ClientNotFound(command.Id);
            return Error.NotFound($"Client '{command.Id}' was not found.");
        }

        Address? address = null;

        if (command.Address is not null)
        {
            address = new Address(
                command.Address.Street,
                command.Address.ExteriorNumber,
                command.Address.InteriorNumber,
                command.Address.Neighborhood,
                command.Address.City,
                command.Address.State,
                command.Address.Country);
        }

        client.UpdateContactInfo(command.Email, command.Phone, address);
        await dbContext.SaveChangesAsync(cancellationToken);

        ContactUpdated(client.Id, client.TaxId);

        return new UpdateClientContactResponse(
            client.Id,
            client.Email,
            client.Phone,
            client.Address is null ? null : new UpdatedAddressDetail(
                client.Address.Street,
                client.Address.ExteriorNumber,
                client.Address.InteriorNumber,
                client.Address.Neighborhood,
                client.Address.City,
                client.Address.State,
                client.Address.Country));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Client {ClientId} not found")]
    private partial void ClientNotFound(Guid clientId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Contact info updated for client {ClientId} (TaxId={TaxId})")]
    private partial void ContactUpdated(Guid clientId, string taxId);
}
