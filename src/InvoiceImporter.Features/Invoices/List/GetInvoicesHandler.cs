using InvoiceImporter.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceImporter.Features.Invoices.List;

public class GetInvoicesHandler(ApplicationDbContext dbContext)
    : IQueryHandler<GetInvoicesQuery, Result<GetInvoicesResponse>>
{
    public async Task<Result<GetInvoicesResponse>> Handle(
        GetInvoicesQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.Invoices
            .Include(i => i.Client)
            .AsNoTracking();

        if (query.From.HasValue)
        {
            q = q.Where(i => i.IssuedAt >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            q = q.Where(i => i.IssuedAt <= query.To.Value);
        }

        if (query.VoucherType.HasValue)
        {
            q = q.Where(i => i.VoucherType == query.VoucherType.Value);
        }

        if (query.ClientId.HasValue)
        {
            q = q.Where(i => i.ClientId == query.ClientId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Term))
        {
            q = q.Where(i =>
                i.Client.Name.Contains(query.Term) ||
                i.Client.TaxId.Contains(query.Term));
        }

        var sortCriteria = query.GetSortCriteria();
        q = q.OrderByOrDefaultDescending(sortCriteria, i => i.IssuedAt);

        var totalCount = await q.CountAsync(cancellationToken);

        var items = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(i => new InvoiceListItem(
                i.Id,
                i.FolioFiscal,
                i.IssuedAt,
                i.StampedAt,
                i.SubTotal,
                i.Total,
                i.Currency,
                i.VoucherType.ToString(),
                i.ClientId,
                i.Client.Name,
                i.Client.TaxId,
                i.Client.Email,
                i.PdfStorageKey != null))
            .ToListAsync(cancellationToken);

        return new GetInvoicesResponse(items, totalCount, query.Page, query.PageSize);
    }
}
