namespace InvoiceImporter.Features.Clients.List;

public record GetClientsQuery(
    string OrderBy = "",
    string Term = "",
    int Page = 1,
    int PageSize = 20) : ListQuery(OrderBy, Term), IQuery<Result<GetClientsResponse>>;
