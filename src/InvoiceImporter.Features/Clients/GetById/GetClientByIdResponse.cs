namespace InvoiceImporter.Features.Clients.GetById;

public record GetClientByIdResponse(
    Guid Id,
    string TaxId,
    string Name,
    string TaxRegime,
    string PostalCode,
    string? Email,
    string? Phone,
    ClientAddressDetail? Address,
    IReadOnlyList<ClientInvoiceItem> RecentInvoices);

public record ClientAddressDetail(
    string Street,
    string ExteriorNumber,
    string? InteriorNumber,
    string Neighborhood,
    string City,
    string State,
    string Country);

public record ClientInvoiceItem(
    Guid Id,
    Guid FolioFiscal,
    DateTime IssuedAt,
    decimal Total,
    string Currency,
    string VoucherType);
