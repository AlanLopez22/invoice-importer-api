using InvoiceImporter.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceImporter.Features.Clients.GetById;

public class GetClientByIdHandler(ApplicationDbContext dbContext)
    : IQueryHandler<GetClientByIdQuery, Result<GetClientByIdResponse>>
{
    public async Task<Result<GetClientByIdResponse>> Handle(
        GetClientByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var client = await dbContext.Clients
            .AsNoTracking()
            .Where(c => c.Id == query.Id)
            .Select(c => new GetClientByIdResponse(
                c.Id,
                c.TaxId,
                c.Name,
                c.TaxRegime,
                c.PostalCode,
                c.Email,
                c.Phone,
                (object?)c.Address == null ? null : new ClientAddressDetail(
                    c.Address.Street,
                    c.Address.ExteriorNumber,
                    c.Address.InteriorNumber,
                    c.Address.Neighborhood,
                    c.Address.City,
                    c.Address.State,
                    c.Address.Country),
                dbContext.Invoices
                    .Where(i => i.ClientId == c.Id)
                    .OrderByDescending(i => i.IssuedAt)
                    .Take(10)
                    .Select(i => new ClientInvoiceItem(
                        i.Id,
                        i.FolioFiscal,
                        i.IssuedAt,
                        i.Total,
                        i.Currency,
                        i.VoucherType.ToString()))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (client is null)
        {
            return Error.NotFound($"Client '{query.Id}' was not found.");
        }

        return client;
    }
}
