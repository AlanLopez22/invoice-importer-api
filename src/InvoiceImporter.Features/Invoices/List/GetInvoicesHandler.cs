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
            var from = DateTime.SpecifyKind(query.From.Value, DateTimeKind.Utc);
            q = q.Where(i => i.IssuedAt >= from);
        }

        if (query.To.HasValue)
        {
            // Include the entire To day by moving to end-of-day
            var to = DateTime.SpecifyKind(query.To.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
            q = q.Where(i => i.IssuedAt <= to);
        }

        if (query.VoucherType.HasValue)
        {
            q = q.Where(i => i.VoucherType == query.VoucherType.Value);
        }

        if (query.ClientId.HasValue)
        {
            q = q.Where(i => i.ClientId == query.ClientId.Value);
        }

        if (query.FolioFiscal.HasValue)
        {
            q = q.Where(i => i.FolioFiscal == query.FolioFiscal.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.CfdiVersion))
        {
            q = q.Where(i => i.CfdiVersion == query.CfdiVersion);
        }

        if (!string.IsNullOrWhiteSpace(query.Term))
        {
            q = q.Where(i =>
                i.Client.Name.Contains(query.Term) ||
                i.Client.TaxId.Contains(query.Term));
        }

        var sortCriteria = query.GetSortCriteria();
        var clientNameSort = sortCriteria.FirstOrDefault(c =>
            string.Equals(c.Name, "ClientName", StringComparison.OrdinalIgnoreCase));

        if (clientNameSort is not null)
        {
            q = clientNameSort.Direction == System.ComponentModel.ListSortDirection.Descending
                ? q.OrderByDescending(i => i.Client.Name)
                : q.OrderBy(i => i.Client.Name);
        }
        else
        {
            q = q.OrderByOrDefaultDescending(sortCriteria, i => i.IssuedAt);
        }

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
