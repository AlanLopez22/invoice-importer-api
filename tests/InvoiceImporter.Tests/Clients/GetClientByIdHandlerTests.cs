using FluentAssertions;
using InvoiceImporter.Domain.Clients;
using InvoiceImporter.Domain.Enums;
using InvoiceImporter.Domain.Invoices;
using InvoiceImporter.Domain.ValueObjects;
using InvoiceImporter.Features.Clients.GetById;
using InvoiceImporter.SharedKernel.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InvoiceImporter.Tests.Clients;

public class GetClientByIdHandlerTests
{
    private static InvoiceImporter.Data.ApplicationDbContext BuildDb()
    {
        var options = new DbContextOptionsBuilder<InvoiceImporter.Data.ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new InvoiceImporter.Data.ApplicationDbContext(options);
    }

    private static Invoice MakeInvoice(Guid clientId) =>
        new(folioFiscal: Guid.NewGuid(),
            cfdiVersion: "4.0",
            issuedAt: DateTime.UtcNow,
            stampedAt: DateTime.UtcNow,
            subTotal: 100m,
            total: 116m,
            currency: "MXN",
            voucherType: VoucherType.Income,
            paymentMethod: "01",
            paymentScheme: PaymentScheme.SinglePayment,
            issuePostalCode: "85170",
            cfdiUsage: "G03",
            clientId: clientId);

    [Fact]
    public async Task Handle_WhenClientExists_ShouldReturnClientDetails()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var client = new Client("AASL851020DF2", "LUIS ENRIQUE ARAIZA", "621", "85170");
        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);

        var result = await new GetClientByIdHandler(db).Handle(
            new GetClientByIdQuery(client.Id), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(client.Id);
        result.Value.TaxId.Should().Be("AASL851020DF2");
        result.Value.Name.Should().Be("LUIS ENRIQUE ARAIZA");
        result.Value.Address.Should().BeNull();
        result.Value.RecentInvoices.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenClientHasAddress_ShouldReturnAddressDetail()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var client = new Client("AASL851020DF2", "LUIS ENRIQUE ARAIZA", "621", "85170");
        client.UpdateContactInfo(null, null, new Address("Calle 5", "10", null, "Centro", "Obregon", "Sonora", "Mexico"));
        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);

        var result = await new GetClientByIdHandler(db).Handle(
            new GetClientByIdQuery(client.Id), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Address.Should().NotBeNull();
        result.Value.Address!.Street.Should().Be("Calle 5");
        result.Value.Address.City.Should().Be("Obregon");
    }

    [Fact]
    public async Task Handle_WhenClientHasInvoices_ShouldReturnRecentInvoices()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var client = new Client("AASL851020DF2", "LUIS ENRIQUE ARAIZA", "621", "85170");
        db.Clients.Add(client);

        var invoices = Enumerable.Range(0, 3).Select(_ => MakeInvoice(client.Id)).ToList();
        db.Invoices.AddRange(invoices);
        await db.SaveChangesAsync(ct);

        var result = await new GetClientByIdHandler(db).Handle(
            new GetClientByIdQuery(client.Id), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.RecentInvoices.Should().HaveCount(3);
    }

    [Fact]
    public async Task Handle_WhenClientHasMoreThan10Invoices_ShouldReturnAtMost10()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var client = new Client("AASL851020DF2", "LUIS ENRIQUE ARAIZA", "621", "85170");
        db.Clients.Add(client);

        var invoices = Enumerable.Range(0, 15).Select(_ => MakeInvoice(client.Id)).ToList();
        db.Invoices.AddRange(invoices);
        await db.SaveChangesAsync(ct);

        var result = await new GetClientByIdHandler(db).Handle(
            new GetClientByIdQuery(client.Id), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.RecentInvoices.Should().HaveCount(10);
    }

    [Fact]
    public async Task Handle_WhenClientNotFound_ShouldReturnNotFound()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();

        var result = await new GetClientByIdHandler(db).Handle(
            new GetClientByIdQuery(Guid.NewGuid()), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.NotFound);
    }
}
