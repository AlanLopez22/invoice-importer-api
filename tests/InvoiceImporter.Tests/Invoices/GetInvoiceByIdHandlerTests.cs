using FluentAssertions;
using InvoiceImporter.Domain.Clients;
using InvoiceImporter.Domain.Enums;
using InvoiceImporter.Domain.Invoices;
using InvoiceImporter.Features.Invoices.GetById;
using InvoiceImporter.SharedKernel.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InvoiceImporter.Tests.Invoices;

public class GetInvoiceByIdHandlerTests
{
    private static InvoiceImporter.Data.ApplicationDbContext BuildDb()
    {
        var options = new DbContextOptionsBuilder<InvoiceImporter.Data.ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new InvoiceImporter.Data.ApplicationDbContext(options);
    }

    private static (Client client, Invoice invoice) Seed(InvoiceImporter.Data.ApplicationDbContext db)
    {
        var client = new Client("AASL851020DF2", "LUIS ENRIQUE ARAIZA", "621", "85170");
        db.Clients.Add(client);

        var invoice = new Invoice(
            folioFiscal: Guid.NewGuid(),
            cfdiVersion: "4.0",
            issuedAt: new DateTime(2024, 5, 9, 7, 53, 4, DateTimeKind.Utc),
            stampedAt: DateTime.UtcNow,
            subTotal: 1400m,
            total: 1624m,
            currency: "MXN",
            voucherType: VoucherType.Income,
            paymentMethod: "01",
            paymentScheme: PaymentScheme.SinglePayment,
            issuePostalCode: "85170",
            cfdiUsage: "G03",
            clientId: client.Id);

        invoice.SetXmlStorageKey("invoices/2024/05/test.xml");
        db.Invoices.Add(invoice);
        db.SaveChanges();
        return (client, invoice);
    }

    [Fact]
    public async Task Handle_WhenInvoiceExists_ShouldReturnFullResponse()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var (client, invoice) = Seed(db);

        var result = await new GetInvoiceByIdHandler(db).Handle(
            new GetInvoiceByIdQuery(invoice.Id), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(invoice.Id);
        result.Value.FolioFiscal.Should().Be(invoice.FolioFiscal);
        result.Value.Total.Should().Be(1624m);
        result.Value.XmlStorageKey.Should().Be("invoices/2024/05/test.xml");
        result.Value.PdfStorageKey.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenInvoiceExists_ShouldIncludeClientDetail()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var (client, invoice) = Seed(db);

        var result = await new GetInvoiceByIdHandler(db).Handle(
            new GetInvoiceByIdQuery(invoice.Id), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Client.Id.Should().Be(client.Id);
        result.Value.Client.TaxId.Should().Be("AASL851020DF2");
        result.Value.Client.Name.Should().Be("LUIS ENRIQUE ARAIZA");
    }

    [Fact]
    public async Task Handle_WhenInvoiceNotFound_ShouldReturnNotFound()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();

        var result = await new GetInvoiceByIdHandler(db).Handle(
            new GetInvoiceByIdQuery(Guid.NewGuid()), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.NotFound);
    }
}
