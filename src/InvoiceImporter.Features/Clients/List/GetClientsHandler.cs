using InvoiceImporter.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceImporter.Features.Clients.List;

public class GetClientsHandler(ApplicationDbContext dbContext)
    : IQueryHandler<GetClientsQuery, Result<GetClientsResponse>>
{
    public async Task<Result<GetClientsResponse>> Handle(
        GetClientsQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.Clients.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Term))
        {
            q = q.Where(c =>
                c.Name.Contains(query.Term) ||
                c.TaxId.Contains(query.Term));
        }

        var sortCriteria = query.GetSortCriteria();
        q = q.OrderByOrDefault(sortCriteria, c => c.Name);

        var totalCount = await q.CountAsync(cancellationToken);

        var items = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new ClientListItem(
                c.Id,
                c.TaxId,
                c.Name,
                c.TaxRegime,
                c.PostalCode,
                c.Email,
                c.Phone,
                dbContext.Invoices.Count(i => i.ClientId == c.Id)))
            .ToListAsync(cancellationToken);

        return new GetClientsResponse(items, totalCount, query.Page, query.PageSize);
    }
}
