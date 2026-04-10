namespace InvoiceImporter.Features.Clients.List;

public record GetClientsResponse(
    IReadOnlyList<ClientListItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

public record ClientListItem(
    Guid Id,
    string TaxId,
    string Name,
    string TaxRegime,
    string PostalCode,
    string? Email,
    string? Phone,
    int InvoiceCount);
