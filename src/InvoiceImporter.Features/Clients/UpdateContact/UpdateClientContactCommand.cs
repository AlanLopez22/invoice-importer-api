namespace InvoiceImporter.Features.Clients.UpdateContact;

public record UpdateClientContactCommand(
    Guid Id,
    string? Email,
    string? Phone,
    UpdateAddressRequest? Address) : ICommand<Result<UpdateClientContactResponse>>;

public record UpdateAddressRequest(
    string Street,
    string ExteriorNumber,
    string? InteriorNumber,
    string Neighborhood,
    string City,
    string State,
    string Country = "Mexico");
