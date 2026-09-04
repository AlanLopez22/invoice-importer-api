using FluentAssertions;
using InvoiceImporter.Domain.Clients;
using InvoiceImporter.Domain.Enums;
using InvoiceImporter.Domain.Invoices;
using InvoiceImporter.Features.Invoices;
using InvoiceImporter.Features.Invoices.Send;
using InvoiceImporter.Notification;
using InvoiceImporter.SharedKernel.Common;
using InvoiceImporter.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace InvoiceImporter.Tests.Invoices;

public class SendInvoiceHandlerTests
{
    private readonly IStorageService _storage = Substitute.For<IStorageService>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();

    private static (InvoiceImporter.Data.ApplicationDbContext db, Invoice invoice) BuildDbWithInvoice(
        string? xmlKey = "invoices/2024/01/test.xml",
        string? pdfKey = "invoices/2024/01/test.pdf")
    {
        var options = new DbContextOptionsBuilder<InvoiceImporter.Data.ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new InvoiceImporter.Data.ApplicationDbContext(options);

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
        if (pdfKey is not null) invoice.SetPdfStorageKey(pdfKey);

        db.Invoices.Add(invoice);
        db.SaveChanges();
        return (db, invoice);
    }

    private SendInvoiceHandler BuildHandler(InvoiceImporter.Data.ApplicationDbContext db) =>
        new(db, _storage, _emailSender, Options.Create(new PdfBrandingSettings()), NullLogger<SendInvoiceHandler>.Instance);

    [Fact]
    public async Task Handle_WithValidCommand_ShouldSendEmailAndReturnSuccess()
    {
        var ct = TestContext.Current.CancellationToken;
        var (db, invoice) = BuildDbWithInvoice();
        _storage.DownloadAsync(Arg.Any<string>(), ct).Returns(_ => new MemoryStream([0x01]));

        var result = await BuildHandler(db).Handle(
            new SendInvoiceCommand(invoice.Id, "client@example.com"), ct);

        result.IsSuccess.Should().BeTrue();
        await _emailSender.Received(1).SendAsync(
            "client@example.com",
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<bool>(),
            Arg.Any<IEnumerable<EmailAttachment>?>(),
            ct);
    }

    [Fact]
    public async Task Handle_WhenInvoiceNotFound_ShouldReturnNotFound()
    {
        var ct = TestContext.Current.CancellationToken;
        var options = new DbContextOptionsBuilder<InvoiceImporter.Data.ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var db = new InvoiceImporter.Data.ApplicationDbContext(options);

        var result = await BuildHandler(db).Handle(
            new SendInvoiceCommand(Guid.NewGuid(), "client@example.com"), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.NotFound);
        await _emailSender.DidNotReceiveWithAnyArgs()
            .SendAsync(default!, default!, default!, default, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Handle_WhenNeitherAttachmentRequested_ShouldReturnValidation()
    {
        var ct = TestContext.Current.CancellationToken;
        var (db, invoice) = BuildDbWithInvoice();

        var result = await BuildHandler(db).Handle(
            new SendInvoiceCommand(invoice.Id, "client@example.com",
                AttachXml: false, AttachPdf: false), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_WhenPdfRequestedButNotGenerated_ShouldReturnValidation()
    {
        var ct = TestContext.Current.CancellationToken;
        var (db, invoice) = BuildDbWithInvoice(pdfKey: null);

        var result = await BuildHandler(db).Handle(
            new SendInvoiceCommand(invoice.Id, "client@example.com",
                AttachXml: false, AttachPdf: true), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.Validation);
        result.Error.Description.Should().Contain("PDF");
    }

    [Fact]
    public async Task Handle_WithOnlyXml_ShouldDownloadXmlOnly()
    {
        var ct = TestContext.Current.CancellationToken;
        var (db, invoice) = BuildDbWithInvoice();
        _storage.DownloadAsync(Arg.Any<string>(), ct).Returns(_ => new MemoryStream([0x01]));

        await BuildHandler(db).Handle(
            new SendInvoiceCommand(invoice.Id, "client@example.com",
                AttachXml: true, AttachPdf: false), ct);

        await _storage.Received(1).DownloadAsync(Arg.Any<string>(), ct);
    }

    [Fact]
    public async Task Handle_WithBothAttachments_ShouldDownloadBothFiles()
    {
        var ct = TestContext.Current.CancellationToken;
        var (db, invoice) = BuildDbWithInvoice();
        _storage.DownloadAsync(Arg.Any<string>(), ct).Returns(_ => new MemoryStream([0x01]));

        await BuildHandler(db).Handle(
            new SendInvoiceCommand(invoice.Id, "client@example.com",
                AttachXml: true, AttachPdf: true), ct);

        await _storage.Received(2).DownloadAsync(Arg.Any<string>(), ct);
    }

    [Fact]
    public async Task Handle_ShouldIncludeInvoiceFolioInEmailSubject()
    {
        var ct = TestContext.Current.CancellationToken;
        var (db, invoice) = BuildDbWithInvoice();
        _storage.DownloadAsync(Arg.Any<string>(), ct).Returns(_ => new MemoryStream([0x01]));

        await BuildHandler(db).Handle(
            new SendInvoiceCommand(invoice.Id, "client@example.com"), ct);

        await _emailSender.Received(1).SendAsync(
            Arg.Any<string>(),
            Arg.Is<string>(s => s.Contains(invoice.FolioFiscal.ToString(), StringComparison.OrdinalIgnoreCase)),
            Arg.Any<string>(),
            Arg.Any<bool>(),
            Arg.Any<IEnumerable<EmailAttachment>?>(),
            ct);
    }
}
