namespace InvoiceImporter.Features.Clients.UpdateContact;

public record UpdateClientContactResponse(
    Guid Id,
    string? Email,
    string? Phone,
    UpdatedAddressDetail? Address);

public record UpdatedAddressDetail(
    string Street,
    string ExteriorNumber,
    string? InteriorNumber,
    string Neighborhood,
    string City,
    string State,
    string Country);
