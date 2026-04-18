using InvoiceImporter.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceImporter.Features.Invoices.GetById;

public class GetInvoiceByIdHandler(ApplicationDbContext dbContext)
    : IQueryHandler<GetInvoiceByIdQuery, Result<GetInvoiceByIdResponse>>
{
    public async Task<Result<GetInvoiceByIdResponse>> Handle(
        GetInvoiceByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var invoice = await dbContext.Invoices
            .Include(i => i.Client)
            .AsNoTracking()
            .Where(i => i.Id == query.Id)
            .Select(i => new GetInvoiceByIdResponse(
                i.Id,
                i.FolioFiscal,
                i.CfdiVersion,
                i.IssuedAt,
                i.StampedAt,
                i.SubTotal,
                i.Total,
                i.Currency,
                i.VoucherType.ToString(),
                i.PaymentMethod,
                i.PaymentScheme.ToString(),
                i.IssuePostalCode,
                i.CfdiUsage,
                i.XmlStorageKey,
                i.PdfStorageKey,
                new InvoiceClientDetail(
                    i.Client.Id,
                    i.Client.TaxId,
                    i.Client.Name,
                    i.Client.TaxRegime,
                    i.Client.PostalCode,
                    i.Client.Email,
                    i.Client.Phone)))
            .FirstOrDefaultAsync(cancellationToken);

        if (invoice is null)
        {
            return Error.NotFound($"Invoice '{query.Id}' was not found.");
        }

        return invoice;
    }
}
