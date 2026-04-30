using FluentAssertions;
using InvoiceImporter.Domain.Enums;
using InvoiceImporter.Domain.Invoices;
using InvoiceImporter.Features.Invoices.Download;
using InvoiceImporter.SharedKernel.Common;
using InvoiceImporter.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace InvoiceImporter.Tests.Invoices;

public class DownloadInvoiceFileHandlerTests
{
    private readonly IStorageService _storage = Substitute.For<IStorageService>();

    private static Invoice BuildInvoice(string? xmlKey = "invoices/2024/01/test.xml", string? pdfKey = null)
    {
        var invoice = new Invoice(
            folioFiscal: Guid.NewGuid(),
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
            clientId: Guid.NewGuid());

        if (xmlKey is not null) invoice.SetXmlStorageKey(xmlKey);
        if (pdfKey is not null) invoice.SetPdfStorageKey(pdfKey);

        return invoice;
    }

    private static InvoiceImporter.Data.ApplicationDbContext BuildDbContext(params Invoice[] invoices)
    {
        var options = new DbContextOptionsBuilder<InvoiceImporter.Data.ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new InvoiceImporter.Data.ApplicationDbContext(options);
        db.Invoices.AddRange(invoices);
        db.SaveChanges();
        return db;
    }

    [Fact]
    public async Task Handle_XmlRequest_WhenXmlExists_ShouldReturnStream()
    {
        var ct = TestContext.Current.CancellationToken;
        var invoice = BuildInvoice(xmlKey: "invoices/2024/01/test.xml");
        using var db = BuildDbContext(invoice);
        var expectedStream = new MemoryStream([0x3C]);
        _storage.DownloadAsync("invoices/2024/01/test.xml", ct).Returns(expectedStream);

        var handler = new DownloadInvoiceFileHandler(db, _storage, NullLogger<DownloadInvoiceFileHandler>.Instance);
        var result = await handler.Handle(
            new DownloadInvoiceFileQuery(invoice.Id, InvoiceFileType.Xml), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.ContentType.Should().Be("application/xml");
        result.Value.FileName.Should().StartWith("CFDI_").And.EndWith(".xml");
        result.Value.Content.Should().BeSameAs(expectedStream);
    }

    [Fact]
    public async Task Handle_PdfRequest_WhenPdfExists_ShouldReturnStream()
    {
        var ct = TestContext.Current.CancellationToken;
        var invoice = BuildInvoice(xmlKey: "invoices/2024/01/test.xml", pdfKey: "invoices/2024/01/test.pdf");
        using var db = BuildDbContext(invoice);
        var expectedStream = new MemoryStream([0x25, 0x50]);
        _storage.DownloadAsync("invoices/2024/01/test.pdf", ct).Returns(expectedStream);

        var handler = new DownloadInvoiceFileHandler(db, _storage, NullLogger<DownloadInvoiceFileHandler>.Instance);
        var result = await handler.Handle(
            new DownloadInvoiceFileQuery(invoice.Id, InvoiceFileType.Pdf), ct);

        result.IsSuccess.Should().BeTrue();
        result.Value!.ContentType.Should().Be("application/pdf");
        result.Value.FileName.Should().EndWith(".pdf");
    }

    [Fact]
    public async Task Handle_WhenInvoiceNotFound_ShouldReturnNotFound()
    {
        var ct = TestContext.Current.CancellationToken;
        using var db = BuildDbContext();

        var handler = new DownloadInvoiceFileHandler(db, _storage, NullLogger<DownloadInvoiceFileHandler>.Instance);
        var result = await handler.Handle(
            new DownloadInvoiceFileQuery(Guid.NewGuid(), InvoiceFileType.Xml), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_XmlRequest_WhenXmlKeyIsNull_ShouldReturnNotFound()
    {
        var ct = TestContext.Current.CancellationToken;
        var invoice = BuildInvoice(xmlKey: null);
        using var db = BuildDbContext(invoice);

        var handler = new DownloadInvoiceFileHandler(db, _storage, NullLogger<DownloadInvoiceFileHandler>.Instance);
        var result = await handler.Handle(
            new DownloadInvoiceFileQuery(invoice.Id, InvoiceFileType.Xml), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.NotFound);
        await _storage.DidNotReceiveWithAnyArgs().DownloadAsync(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Handle_PdfRequest_WhenPdfKeyIsNull_ShouldReturnNotFound()
    {
        var ct = TestContext.Current.CancellationToken;
        var invoice = BuildInvoice(xmlKey: "invoices/2024/01/test.xml", pdfKey: null);
        using var db = BuildDbContext(invoice);

        var handler = new DownloadInvoiceFileHandler(db, _storage, NullLogger<DownloadInvoiceFileHandler>.Instance);
        var result = await handler.Handle(
            new DownloadInvoiceFileQuery(invoice.Id, InvoiceFileType.Pdf), ct);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.NotFound);
    }
}
