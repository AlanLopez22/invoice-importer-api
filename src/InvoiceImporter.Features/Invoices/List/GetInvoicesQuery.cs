using InvoiceImporter.Domain.Enums;

namespace InvoiceImporter.Features.Invoices.List;

public record GetInvoicesQuery(
    string OrderBy = "",
    string Term = "",
    int Page = 1,
    int PageSize = 20,
    DateTime? From = null,
    DateTime? To = null,
    VoucherType? VoucherType = null,
    Guid? ClientId = null,
    Guid? FolioFiscal = null,
    string? CfdiVersion = null) : ListQuery(OrderBy, Term), IQuery<Result<GetInvoicesResponse>>;
