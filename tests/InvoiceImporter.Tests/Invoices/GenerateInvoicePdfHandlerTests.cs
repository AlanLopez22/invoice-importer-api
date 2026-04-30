using FluentAssertions;
using InvoiceImporter.Domain.Clients;
using InvoiceImporter.Domain.Enums;
using InvoiceImporter.Domain.Invoices;
using InvoiceImporter.Features.Invoices;
using InvoiceImporter.Features.Invoices.GeneratePdf;
using InvoiceImporter.SharedKernel.Common;
using InvoiceImporter.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace InvoiceImporter.Tests.Invoices;

public class GenerateInvoicePdfHandlerTests
{
    private readonly IStorageService _storage = Substitute.For<IStorageService>();
    private readonly IWebHostEnvironment _env = Substitute.For<IWebHostEnvironment>();

    public GenerateInvoicePdfHandlerTests()
    {
        _env.ContentRootPath.Returns(Path.GetTempPath());
    }

    private static IOptions<PdfBrandingSettings> NoBrandingOptions() =>
        Options.Create(new PdfBrandingSettings());

    private static InvoiceImporter.Data.ApplicationDbContext BuildDb()
    {
        var options = new DbContextOptionsBuilder<InvoiceImporter.Data.ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new InvoiceImporter.Data.ApplicationDbContext(options);
    }

    private static Invoice SeedInvoice(
        InvoiceImporter.Data.ApplicationDbContext db,
        string? xmlKey = "invoices/2024/05/test.xml")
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

        if (xmlKey is not null) invoice.SetXmlStorageKey(xmlKey);
        db.Invoices.Add(invoice);
        db.SaveChanges();
        return invoice;
    }

    private GenerateInvoicePdfHandler BuildHandler(InvoiceImporter.Data.ApplicationDbContext db) =>
        new(db, _storage, NoBrandingOptions(), _env, NullLogger<GenerateInvoicePdfHandler>.Instance);

    [Fact]
    public async Task Handle_WhenInvoiceNotFound_ShouldReturnNotFound()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();

        var result = await BuildHandler(db).Handle(
            new GenerateInvoicePdfCommand(Guid.NewGuid()), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_WhenXmlKeyIsNull_ShouldReturnValidation()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var invoice = SeedInvoice(db, xmlKey: null);

        var result = await BuildHandler(db).Handle(
            new GenerateInvoicePdfCommand(invoice.Id), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.Validation);
        result.Error.Description.Should().Contain("XML");
    }

    [Fact]
    public async Task Handle_WhenStoredXmlIsInvalid_ShouldReturnValidation()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var invoice = SeedInvoice(db);

        // Return corrupted bytes from storage
        _storage.DownloadAsync(Arg.Any<string>(), ct)
            .Returns(_ => new MemoryStream([0xFF, 0xFE, 0x00]));

        var result = await BuildHandler(db).Handle(
            new GenerateInvoicePdfCommand(invoice.Id), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.Validation);
        result.Error.Description.Should().Contain("Failed to parse CFDI XML");
    }

    [Fact]
    public async Task Handle_WhenStoredXmlIsInvalid_ShouldNotUploadPdf()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDb();
        var invoice = SeedInvoice(db);

        _storage.DownloadAsync(Arg.Any<string>(), ct)
            .Returns(_ => new MemoryStream([0xFF, 0xFE, 0x00]));

        await BuildHandler(db).Handle(new GenerateInvoicePdfCommand(invoice.Id), ct);

        await _storage.DidNotReceive().UploadAsync(
            Arg.Any<string>(), Arg.Any<Stream>(), Arg.Any<string>(), ct);
    }
}
