using FluentAssertions;
using InvoiceImporter.Domain.Enums;
using InvoiceImporter.Features.Invoices.Import;
using InvoiceImporter.SharedKernel.Common;
using InvoiceImporter.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace InvoiceImporter.Tests.Invoices;

public class ImportInvoiceHandlerTests
{
    private readonly IStorageService _storage = Substitute.For<IStorageService>();

    private static InvoiceImporter.Data.ApplicationDbContext BuildDb() =>
        new(new DbContextOptionsBuilder<InvoiceImporter.Data.ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private ImportInvoiceHandler BuildHandler(InvoiceImporter.Data.ApplicationDbContext db) =>
        new(db, _storage, NullLogger<ImportInvoiceHandler>.Instance);

    [Fact]
    public async Task Handle_WithValidXml_ShouldReturnImportedInvoice()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var xml = CfdiXmlBuilder.Build();

        var result = await BuildHandler(db).Handle(
            new ImportInvoiceCommand(xml, "invoice.xml"), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.FolioFiscal.Should().NotBeEmpty();
        result.Value.ClientName.Should().NotBeNullOrWhiteSpace();
        result.Value.ClientName.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Handle_WithValidXml_ShouldUploadXmlToStorage()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var xml = CfdiXmlBuilder.Build();

        await BuildHandler(db).Handle(
            new ImportInvoiceCommand(xml, "invoice.xml"), ct);

        await _storage.Received(1).UploadAsync(
            Arg.Any<string>(), Arg.Any<Stream>(), "application/xml", ct);
    }

    [Fact]
    public async Task Handle_WithValidXml_ShouldPersistInvoiceAndClient()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var xml = CfdiXmlBuilder.Build();

        var result = await BuildHandler(db).Handle(
            new ImportInvoiceCommand(xml, "invoice.xml"), ct);

        var invoice = await db.Invoices.FindAsync([result.Value!.Id], ct);
        var client = await db.Clients.FindAsync([result.Value.ClientId], ct);

        invoice.Should().NotBeNull();
        client.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WhenClientAlreadyExists_ShouldUpdateClientAndNotDuplicate()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var xml = CfdiXmlBuilder.Build();

        // first import creates the client
        await BuildHandler(db).Handle(new ImportInvoiceCommand(xml, "invoice.xml"), ct);

        // second import with different folio but same RFC → should update, not add a new client
        var xml2 = CfdiXmlBuilder.Build(uuid: Guid.NewGuid().ToString().ToUpperInvariant());

        await BuildHandler(db).Handle(new ImportInvoiceCommand(xml2, "invoice2.xml"), ct);

        var clientCount = await db.Clients.CountAsync(ct);
        clientCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WhenFolioFiscalAlreadyImported_ShouldReturnConflict()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var xml = CfdiXmlBuilder.Build();

        await BuildHandler(db).Handle(new ImportInvoiceCommand(xml, "invoice.xml"), ct);
        var result = await BuildHandler(db).Handle(new ImportInvoiceCommand(xml, "invoice.xml"), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public async Task Handle_WithInvalidXml_ShouldReturnValidationError()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();

        var result = await BuildHandler(db).Handle(
            new ImportInvoiceCommand([0xFF, 0xFE], "bad.xml"), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_WithUnknownVoucherType_ShouldReturnValidationError()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var xml = CfdiXmlBuilder.Build(tipoComprobante: "Z");

        var result = await BuildHandler(db).Handle(
            new ImportInvoiceCommand(xml, "invoice.xml"), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_StorageKeyFormat_ShouldContainFolioFiscal()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var xml = CfdiXmlBuilder.Build();

        var result = await BuildHandler(db).Handle(
            new ImportInvoiceCommand(xml, "invoice.xml"), ct);

        await _storage.Received(1).UploadAsync(
            Arg.Is<string>(k => k.Contains(result.Value!.FolioFiscal.ToString()) && k.EndsWith(".xml")),
            Arg.Any<Stream>(), "application/xml", ct);
    }
}
