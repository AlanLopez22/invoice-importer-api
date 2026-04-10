using System.Globalization;
using InvoiceImporter.Features.Invoices.Import;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InvoiceImporter.Features.Invoices;

internal sealed class CfdiInvoiceDocument : IDocument
{
    private readonly CfdiPdfData _d;
    private readonly string _qrUrl;

    private const float SmallFont = 7f;
    private const float NormalFont = 7.5f;
    private const float LabelFont = 6.5f;
    private const string NavyBlue = "#1a3a5c";
    private const string MediumBlue = "#2e6db4";
    private const string LightBlue = "#dce6f1";
    private const string LightGray = "#f5f5f5";
    private const string BorderGray = "#c0c0c0";

    private static readonly string[] ConceptosHeaders =
    [
        "Clave\nprod/serv",
        "No.\nidentificación",
        "Cantidad",
        "Clave\nunidad",
        "Unidad",
        "Valor\nunitario",
        "Importe",
        "Descuento",
        "Objeto\nimpuesto"
    ];

    private static readonly string[] TaxHeaders =
        ["Tipo de impuesto", "Tipo de factor", "Tasa o cuota", "Base", "Importe"];

    public CfdiInvoiceDocument(CfdiPdfData data)
    {
        _d = data;
        _qrUrl = BuildQrUrl(data);
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"CFDI {_d.FolioFiscal}",
        Author = _d.IssuerName,
    };

    public DocumentSettings GetSettings() => DocumentSettings.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.Letter);
            page.MarginHorizontal(1.2f, Unit.Centimetre);
            page.MarginVertical(1f, Unit.Centimetre);
            page.DefaultTextStyle(x => x.FontSize(NormalFont).FontFamily(Fonts.Arial));

            page.Content().Column(col =>
            {
                col.Item().Element(ComposeHeader);
                col.Item().PaddingTop(4).Element(ComposeConceptos);
                col.Item().PaddingTop(4).Element(ComposeTotals);
                col.Item().PaddingTop(6).Element(ComposeSeals);
                col.Item().PaddingTop(6).Element(ComposeStampSection);
            });

            page.Footer().Element(ComposeFooter);
        });
    }

    // ─── Header ────────────────────────────────────────────────────────────────

    private void ComposeHeader(IContainer container)
    {
        container.Border(0.5f).BorderColor(BorderGray).Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.RelativeColumn(55);
                c.RelativeColumn(45);
            });

            // Left: issuer + receiver
            table.Cell().BorderRight(0.5f).BorderColor(BorderGray).Column(col =>
            {
                col.Item().Background(NavyBlue).Padding(4)
                    .Text("EMISOR").FontColor(Colors.White).Bold().FontSize(SmallFont);

                col.Item().Padding(4).Column(inner =>
                {
                    inner.Item().LabelValue("RFC", _d.IssuerTaxId);
                    inner.Item().LabelValue("Razón social", _d.IssuerName);
                    inner.Item().LabelValue("Régimen fiscal",
                        $"{_d.IssuerTaxRegimeCode} - {CfdiCatalogs.TaxRegimeName(_d.IssuerTaxRegimeCode)}");
                });

                col.Item().Background(NavyBlue).Padding(4)
                    .Text("RECEPTOR").FontColor(Colors.White).Bold().FontSize(SmallFont);

                col.Item().Padding(4).Column(inner =>
                {
                    inner.Item().LabelValue("RFC", _d.ReceiverTaxId);
                    inner.Item().LabelValue("Razón social", _d.ReceiverName);
                    inner.Item().LabelValue("Código postal", _d.ReceiverPostalCode);
                    inner.Item().LabelValue("Régimen fiscal",
                        $"{_d.ReceiverTaxRegimeCode} - {CfdiCatalogs.TaxRegimeName(_d.ReceiverTaxRegimeCode)}");
                    inner.Item().LabelValue("Uso del CFDI",
                        $"{_d.CfdiUsageCode} - {CfdiCatalogs.CfdiUsageName(_d.CfdiUsageCode)}");
                });
            });

            // Right: CFDI metadata
            table.Cell().Column(col =>
            {
                col.Item().Background(NavyBlue).Padding(4)
                    .Text("DATOS DEL COMPROBANTE").FontColor(Colors.White).Bold().FontSize(SmallFont);

                col.Item().Padding(4).Column(inner =>
                {
                    inner.Item().LabelValue("Folio fiscal (UUID)",
                        _d.FolioFiscal.ToString().ToUpperInvariant());

                    var seriesFolio = string.Join(" / ",
                        new[] { _d.Serie, _d.Folio }.Where(s => !string.IsNullOrWhiteSpace(s)));
                    if (!string.IsNullOrWhiteSpace(seriesFolio))
                        inner.Item().LabelValue("Serie / Folio", seriesFolio);

                    inner.Item().LabelValue("No. serie del CSD", _d.NoCertificado);
                    inner.Item().LabelValue("No. serie del certif. SAT", _d.CertifierCertNo);
                    inner.Item().LabelValue("Lugar de expedición",
                        $"C.P. {_d.IssuePostalCode}");
                    inner.Item().LabelValue("Fecha y hora de emisión",
                        _d.IssuedAt.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture));
                    inner.Item().LabelValue("Fecha y hora de certificación",
                        _d.StampedAt.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture));
                    inner.Item().LabelValue("Efecto del comprobante",
                        $"{_d.VoucherTypeCode} - {CfdiCatalogs.VoucherTypeName(_d.VoucherTypeCode)}");
                    inner.Item().LabelValue("Exportación",
                        $"{_d.ExportCode} - {CfdiCatalogs.ExportName(_d.ExportCode)}");
                    inner.Item().LabelValue("Versión CFDI", _d.CfdiVersion);

                    if (_d.ExchangeRate.HasValue && _d.Currency != "MXN")
                        inner.Item().LabelValue("Tipo de cambio",
                            _d.ExchangeRate.Value.ToString("F6", CultureInfo.InvariantCulture));
                });
            });
        });
    }

    // ─── Conceptos ─────────────────────────────────────────────────────────────

    private void ComposeConceptos(IContainer container)
    {
        container.Column(col =>
        {
            col.Item().Background(MediumBlue).Padding(4)
                .Text("CONCEPTOS").FontColor(Colors.White).Bold().FontSize(SmallFont);

            col.Item().Border(0.5f).BorderColor(BorderGray).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(8);
                    c.RelativeColumn(7);
                    c.RelativeColumn(5);
                    c.RelativeColumn(5);
                    c.RelativeColumn(6);
                    c.RelativeColumn(9);
                    c.RelativeColumn(9);
                    c.RelativeColumn(8);
                    c.RelativeColumn(7);
                });

                table.Header(h =>
                {
                    foreach (var header in ConceptosHeaders)
                    {
                        h.Cell().Background(LightBlue).BorderBottom(0.5f).BorderColor(BorderGray)
                            .Padding(3).Text(header).FontSize(LabelFont).Bold().AlignCenter();
                    }
                });

                foreach (var (item, idx) in _d.LineItems.Select((x, i) => (x, i)))
                {
                    string bg = idx % 2 == 0 ? Colors.White : LightGray;

                    table.Cell().Background(bg).BorderBottom(0.3f).BorderColor(BorderGray)
                        .Padding(2).Text(item.ProductServiceCode).FontSize(SmallFont).AlignCenter();
                    table.Cell().Background(bg).BorderBottom(0.3f).BorderColor(BorderGray)
                        .Padding(2).Text(item.ItemNumber ?? string.Empty).FontSize(SmallFont).AlignCenter();
                    table.Cell().Background(bg).BorderBottom(0.3f).BorderColor(BorderGray)
                        .Padding(2).Text(FormatDecimal(item.Quantity)).FontSize(SmallFont).AlignRight();
                    table.Cell().Background(bg).BorderBottom(0.3f).BorderColor(BorderGray)
                        .Padding(2).Text(item.UnitCode).FontSize(SmallFont).AlignCenter();
                    table.Cell().Background(bg).BorderBottom(0.3f).BorderColor(BorderGray)
                        .Padding(2).Text(item.Unit ?? string.Empty).FontSize(SmallFont).AlignCenter();
                    table.Cell().Background(bg).BorderBottom(0.3f).BorderColor(BorderGray)
                        .Padding(2).Text(FormatMoney(item.UnitValue)).FontSize(SmallFont).AlignRight();
                    table.Cell().Background(bg).BorderBottom(0.3f).BorderColor(BorderGray)
                        .Padding(2).Text(FormatMoney(item.Amount)).FontSize(SmallFont).AlignRight();
                    table.Cell().Background(bg).BorderBottom(0.3f).BorderColor(BorderGray)
                        .Padding(2)
                        .Text(item.Discount.HasValue ? FormatMoney(item.Discount.Value) : string.Empty)
                        .FontSize(SmallFont).AlignRight();
                    table.Cell().Background(bg).BorderBottom(0.3f).BorderColor(BorderGray)
                        .Padding(2).Text(item.TaxObjectCode).FontSize(SmallFont).AlignCenter();

                    // Description row spanning all columns
                    table.Cell().ColumnSpan(9).Background(bg).BorderBottom(0.5f).BorderColor(BorderGray)
                        .PaddingLeft(6).PaddingRight(2).PaddingBottom(2)
                        .Text(item.Description).FontSize(SmallFont).Italic();

                    // Per-item tax sub-table
                    if (item.Taxes.Count > 0)
                    {
                        table.Cell().ColumnSpan(9).Background(bg).BorderBottom(0.5f).BorderColor(BorderGray)
                            .PaddingLeft(10).PaddingRight(4).PaddingBottom(3)
                            .Element(cell => ComposeItemTaxes(cell, item.Taxes));
                    }
                }
            });
        });
    }

    private static void ComposeItemTaxes(IContainer container, IReadOnlyList<CfdiItemTax> taxes)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.RelativeColumn(12);
                c.RelativeColumn(10);
                c.RelativeColumn(10);
                c.RelativeColumn(15);
                c.RelativeColumn(15);
            });

            table.Header(h =>
            {
                foreach (var hdr in TaxHeaders)
                {
                    h.Cell().Background("#e8f0f8").Padding(2)
                        .Text(hdr).FontSize(LabelFont).Bold().AlignCenter();
                }
            });

            foreach (var tax in taxes)
            {
                var label = $"{(tax.IsTransfer ? "Traslado" : "Retención")} {CfdiCatalogs.TaxName(tax.TaxCode)}";
                table.Cell().Padding(2).Text(label).FontSize(LabelFont).AlignCenter();
                table.Cell().Padding(2).Text(tax.TaxFactor).FontSize(LabelFont).AlignCenter();
                table.Cell().Padding(2)
                    .Text(tax.Rate.HasValue ? FormatRate(tax.Rate.Value) : "Exento")
                    .FontSize(LabelFont).AlignRight();
                table.Cell().Padding(2).Text(FormatMoney(tax.Base)).FontSize(LabelFont).AlignRight();
                table.Cell().Padding(2)
                    .Text(tax.Amount.HasValue ? FormatMoney(tax.Amount.Value) : string.Empty)
                    .FontSize(LabelFont).AlignRight();
            }
        });
    }

    // ─── Totals ────────────────────────────────────────────────────────────────

    private void ComposeTotals(IContainer container)
    {
        container.Row(row =>
        {
            // Left: payment info
            row.RelativeItem(55).Border(0.5f).BorderColor(BorderGray).Column(col =>
            {
                col.Item().Background(MediumBlue).Padding(4)
                    .Text("INFORMACIÓN DE PAGO").FontColor(Colors.White).Bold().FontSize(SmallFont);

                col.Item().Padding(4).Column(inner =>
                {
                    inner.Item().LabelValue("Moneda",
                        $"{_d.Currency} - {CfdiCatalogs.CurrencyName(_d.Currency)}");

                    if (!string.IsNullOrWhiteSpace(_d.PaymentMethodCode))
                        inner.Item().LabelValue("Forma de pago",
                            $"{_d.PaymentMethodCode} - {CfdiCatalogs.PaymentMethodName(_d.PaymentMethodCode)}");

                    if (!string.IsNullOrWhiteSpace(_d.PaymentSchemeCode))
                        inner.Item().LabelValue("Método de pago",
                            $"{_d.PaymentSchemeCode} - {CfdiCatalogs.PaymentSchemeName(_d.PaymentSchemeCode)}");
                });
            });

            row.ConstantItem(8);

            // Right: amounts
            row.RelativeItem(37).Border(0.5f).BorderColor(BorderGray).Column(col =>
            {
                col.Item().Background(MediumBlue).Padding(4)
                    .Text("IMPORTES").FontColor(Colors.White).Bold().FontSize(SmallFont);

                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn();
                        c.ConstantColumn(75);
                    });

                    void AddRow(string label, string value, bool bold = false)
                    {
                        if (bold)
                        {
                            t.Cell().BorderBottom(0.3f).BorderColor(BorderGray)
                                .PaddingLeft(6).PaddingVertical(2).Text(label).Bold().FontSize(NormalFont);
                            t.Cell().BorderBottom(0.3f).BorderColor(BorderGray)
                                .PaddingRight(6).PaddingVertical(2).Text(value).Bold().FontSize(NormalFont).AlignRight();
                        }
                        else
                        {
                            t.Cell().BorderBottom(0.3f).BorderColor(BorderGray)
                                .PaddingLeft(6).PaddingVertical(2).Text(label).FontSize(NormalFont);
                            t.Cell().BorderBottom(0.3f).BorderColor(BorderGray)
                                .PaddingRight(6).PaddingVertical(2).Text(value).FontSize(NormalFont).AlignRight();
                        }
                    }

                    AddRow("Subtotal", FormatMoney(_d.SubTotal));

                    if (_d.Discount.HasValue && _d.Discount.Value != 0)
                        AddRow("Descuento", $"- {FormatMoney(_d.Discount.Value)}");

                    foreach (var tax in _d.InvoiceTaxes)
                    {
                        var rateLabel = tax.Rate.HasValue ? $" ({FormatRate(tax.Rate.Value)})" : " (Exento)";
                        var kind = tax.IsTransfer ? "Traslado" : "Retención";
                        AddRow($"{CfdiCatalogs.TaxName(tax.TaxCode)} {kind}{rateLabel}",
                            tax.Amount.HasValue ? FormatMoney(tax.Amount.Value) : "-");
                    }

                    AddRow("Total", FormatMoney(_d.Total), bold: true);
                });
            });
        });
    }

    // ─── Seals ─────────────────────────────────────────────────────────────────

    private void ComposeSeals(IContainer container)
    {
        container.Column(col =>
        {
            col.Item().Border(0.5f).BorderColor(BorderGray).Column(inner =>
            {
                inner.Item().Background(LightBlue).Padding(3)
                    .Text("Sello digital del CFDI").FontSize(SmallFont).Bold();
                inner.Item().Padding(3).Text(t =>
                {
                    t.Span(_d.CfdiSeal).FontSize(6f).FontFamily("Courier New");
                });
            });

            col.Item().PaddingTop(4).Border(0.5f).BorderColor(BorderGray).Column(inner =>
            {
                inner.Item().Background(LightBlue).Padding(3)
                    .Text("Sello digital del SAT").FontSize(SmallFont).Bold();
                inner.Item().Padding(3).Text(t =>
                {
                    t.Span(_d.SatSeal).FontSize(6f).FontFamily("Courier New");
                });
            });
        });
    }

    // ─── Stamp section (QR + certifier info) ───────────────────────────────────

    private void ComposeStampSection(IContainer container)
    {
        var qrBytes = GenerateQrCodePng(_qrUrl);

        container.Border(0.5f).BorderColor(BorderGray).Row(row =>
        {
            // QR code image
            row.ConstantItem(85).Padding(4).Image(qrBytes);

            // Certifier info
            row.RelativeItem().Padding(4).Column(col =>
            {
                col.Item().Background(LightBlue).Padding(2)
                    .Text("Información del timbre").FontSize(SmallFont).Bold();

                col.Item().PaddingTop(3).Column(inner =>
                {
                    inner.Item().LabelValue("RFC proveedor de certificación", _d.CertifierTaxId);
                    inner.Item().LabelValue("No. serie certificado SAT", _d.CertifierCertNo);
                    inner.Item().LabelValue("Fecha y hora de certificación",
                        _d.StampedAt.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture));
                    inner.Item().LabelValue("Folio fiscal (UUID)",
                        _d.FolioFiscal.ToString().ToUpperInvariant());
                    inner.Item().PaddingTop(4).Text(t =>
                    {
                        t.Span("Verificar en: ").FontSize(LabelFont).Bold();
                        t.Span(_qrUrl).FontSize(LabelFont).FontColor(MediumBlue);
                    });
                });
            });
        });
    }

    // ─── Footer ────────────────────────────────────────────────────────────────

    private static void ComposeFooter(IContainer container)
    {
        container.BorderTop(0.5f).BorderColor(BorderGray).PaddingTop(4).Row(row =>
        {
            row.RelativeItem().Text(t =>
            {
                t.Span("Este documento es una representación impresa de un CFDI")
                    .FontSize(LabelFont).Italic();
            });

            row.AutoItem().Text(t =>
            {
                t.Span("Página ").FontSize(LabelFont);
                t.CurrentPageNumber().FontSize(LabelFont);
                t.Span(" de ").FontSize(LabelFont);
                t.TotalPages().FontSize(LabelFont);
            });
        });
    }

    // ─── Helpers ───────────────────────────────────────────────────────────────

    private static string FormatMoney(decimal value) =>
        value.ToString("N2", CultureInfo.InvariantCulture);

    private static string FormatDecimal(decimal value) =>
        value.ToString("G", CultureInfo.InvariantCulture);

    private static string FormatRate(decimal rate) =>
        (rate * 100m).ToString("G8", CultureInfo.InvariantCulture).TrimEnd('0').TrimEnd('.') + "%";

    private static string BuildQrUrl(CfdiPdfData data)
    {
        var lastEight = data.CfdiSeal.Length >= 8
            ? data.CfdiSeal[^8..]
            : data.CfdiSeal;

        return "https://verificacfdi.facturaelectronica.sat.gob.mx/default.aspx" +
               $"?id={data.FolioFiscal}" +
               $"&re={Uri.EscapeDataString(data.IssuerTaxId)}" +
               $"&rr={Uri.EscapeDataString(data.ReceiverTaxId)}" +
               $"&tt={data.Total.ToString("F6", CultureInfo.InvariantCulture)}" +
               $"&fe={Uri.EscapeDataString(lastEight)}";
    }

    private static byte[] GenerateQrCodePng(string content)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        using var qrCode = new PngByteQRCode(qrData);
        return qrCode.GetGraphic(4);
    }
}

// File-scoped extension to keep label/value rendering DRY
file static class ContainerLabelExtensions
{
    internal static void LabelValue(this IContainer container, string label, string value)
    {
        container.Column(col =>
        {
            col.Item().Text(label).FontSize(6f).FontColor("#555555");
            col.Item().PaddingBottom(2).Text(value).FontSize(7.5f);
        });
    }
}
