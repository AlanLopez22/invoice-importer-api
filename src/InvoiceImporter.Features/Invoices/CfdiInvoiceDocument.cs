using System.Globalization;
using System.Text;
using InvoiceImporter.Features.Invoices.Import;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InvoiceImporter.Features.Invoices;

internal sealed class CfdiInvoiceDocument : IDocument
{
    private readonly CfdiPdfData _d;
    private readonly PdfBrandingSettings _branding;
    private readonly string _qrUrl;
    private readonly string _cadenaOriginal;
    private readonly byte[]? _topLogo;
    private readonly byte[]? _bottomLogo;

    private const float LargeFont = 18f;
    private const float MediumFont = 9f;
    private const float DataFont = 7.5f;
    private const float SmallFont = 6.5f;
    private const float SealFont = 6f;

    public CfdiInvoiceDocument(
        CfdiPdfData data,
        PdfBrandingSettings branding,
        byte[]? topLogo,
        byte[]? bottomLogo)
    {
        _d = data;
        _branding = branding;
        _topLogo = topLogo;
        _bottomLogo = bottomLogo;
        _qrUrl = BuildQrUrl(data);
        _cadenaOriginal = BuildCadenaOriginal(data);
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
            page.MarginHorizontal(1.0f, Unit.Centimetre);
            page.MarginVertical(0.8f, Unit.Centimetre);
            page.DefaultTextStyle(x => x.FontSize(DataFont).FontFamily(Fonts.Arial));

            page.Content().Column(col =>
            {
                col.Item().Element(ComposeCompanyHeader);
                col.Item().PaddingTop(4).Element(ComposeInfoTables);
                col.Item().PaddingTop(4).Element(ComposeConceptos);
                col.Item().PaddingTop(4).Element(ComposeTotals);
                col.Item().PaddingTop(6).Element(ComposeSealsAndQr);
                col.Item().PaddingTop(4).Element(ComposeCadenaOriginal);
                col.Item().PaddingTop(3).Table(t =>
                {
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(2);
                        c.RelativeColumn(3);
                        c.RelativeColumn(2);
                        c.RelativeColumn(2);
                    });
                    t.Cell().Element(c => c.Padding(2)).Text(tx =>
                    {
                        tx.Span("RFC del proveedor de certificación: ").Bold().FontSize(DataFont);
                    });
                    t.Cell().Element(c => c.Padding(2)).Text(_d.CertifierTaxId).FontSize(DataFont);
                    t.Cell().Element(c => c.Padding(2)).Text(tx =>
                    {
                        tx.Span("Fecha y hora de certificación: ").Bold().FontSize(DataFont);
                    });
                    t.Cell().Element(c => c.Padding(2)).Text(
                        _d.StampedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
                        .FontSize(DataFont);

                    t.Cell().ColumnSpan(2).Element(c => c.Padding(2)).Text(tx =>
                    {
                        tx.Span("No. de serie del certificado SAT: ").Bold().FontSize(DataFont);
                        tx.Span(_d.CertifierCertNo).FontSize(DataFont);
                    });
                    t.Cell().ColumnSpan(2);
                });
            });

            page.Footer().Element(ComposeFooter);
        });
    }

    // ─── Company Header ───────────────────────────────────────────────────────

    private void ComposeCompanyHeader(IContainer container)
    {
        container.Layers(layers =>
        {
            if (_topLogo is not null)
            {
                layers.Layer().AlignLeft().PaddingTop(20).Width(200).Image(_topLogo).FitArea();
            }

            layers.PrimaryLayer().MinHeight(70).Column(col =>
            {
                var displayName = !string.IsNullOrWhiteSpace(_branding.CompanyName)
                    ? _branding.CompanyName!
                    : _d.IssuerName;

                col.Item().Text(t =>
                    t.Span(displayName).Bold().FontSize(LargeFont));
                col.Item().PaddingTop(1).Text(t =>
                    t.Span(_d.IssuerName).FontSize(MediumFont));
                col.Item().PaddingTop(1).Text(t =>
                    t.Span($"RFC: {_d.IssuerTaxId}").FontSize(MediumFont));
            });
        });
    }

    // ─── Info tables ─────────────────────────────────────────────────────────

    private void ComposeInfoTables(IContainer container)
    {
        container.Column(col =>
        {
            // Band 1: Folio Fiscal | No. Certificado | Fecha | Folio
            col.Item().Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);
                    c.RelativeColumn(3);
                    c.RelativeColumn(2);
                    c.RelativeColumn(1);
                });
                t.Cell().TH("FOLIO FISCAL");
                t.Cell().TH("NO. CERTIFICADO");
                t.Cell().TH("CÓDIGO POSTAL, FECHA Y HORA DE EMISIÓN");
                t.Cell().TH("FOLIO");

                t.Cell().TD().DefaultTextStyle(s => s.FontSize(SmallFont))
                    .Text(_d.FolioFiscal.ToString().ToUpperInvariant());
                t.Cell().TD().DefaultTextStyle(s => s.FontSize(SmallFont))
                    .Text(_d.NoCertificado);
                t.Cell().TD().AlignCenter()
                    .Text($"{_d.IssuePostalCode} {_d.IssuedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}");
                t.Cell().TD().AlignCenter()
                    .Text(_d.Folio ?? "-");
            });

            // Band 2: Tipo Comprobante | Régimen Fiscal | Exportación | Lugar Expedición
            col.Item().PaddingTop(1).Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.RelativeColumn();
                    c.RelativeColumn(2);
                    c.RelativeColumn();
                    c.RelativeColumn();
                });
                t.Cell().TH("EFECTO DE COMPROBANTE");
                t.Cell().TH("RÉGIMEN FISCAL");
                t.Cell().TH("EXPORTACIÓN");
                t.Cell().TH("LUGAR DE EXPEDICIÓN");

                t.Cell().TD().AlignCenter()
                    .Text(CfdiCatalogs.VoucherTypeName(_d.VoucherTypeCode));
                t.Cell().TD().AlignCenter().DefaultTextStyle(s => s.FontSize(SmallFont))
                    .Text(CfdiCatalogs.TaxRegimeName(_d.IssuerTaxRegimeCode));
                t.Cell().TD().AlignCenter().DefaultTextStyle(s => s.FontSize(SmallFont))
                    .Text(CfdiCatalogs.ExportName(_d.ExportCode));
                t.Cell().TD().AlignCenter()
                    .Text(_d.IssuePostalCode);
            });

            // Band 3 row 1: Nombre | RFC | Código Postal | Régimen Fiscal del Receptor
            col.Item().PaddingTop(1).Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);
                    c.RelativeColumn(2);
                    c.RelativeColumn(1);
                    c.RelativeColumn(3);
                });
                t.Cell().TH("NOMBRE DEL RECEPTOR");
                t.Cell().TH("R.F.C. DEL RECEPTOR");
                t.Cell().TH("CÓDIGO POSTAL DEL RECEPTOR");
                t.Cell().TH("RÉGIMEN FISCAL RECEPTOR");

                t.Cell().TD().Text(_d.ReceiverName);
                t.Cell().TD().AlignCenter().Text(_d.ReceiverTaxId);
                t.Cell().TD().AlignCenter().Text(_d.ReceiverPostalCode);
                t.Cell().TD().DefaultTextStyle(s => s.FontSize(SmallFont))
                    .Text(CfdiCatalogs.TaxRegimeName(_d.ReceiverTaxRegimeCode));
            });

            // Band 3 row 2: Uso CFDI
            col.Item().PaddingTop(1).Table(t =>
            {
                t.ColumnsDefinition(c => c.RelativeColumn());
                t.Cell().TH("USO CFDI");
                t.Cell().TD().DefaultTextStyle(s => s.FontSize(SmallFont))
                    .Text(CfdiCatalogs.CfdiUsageName(_d.CfdiUsageCode));
            });
        });
    }

    // ─── Conceptos ───────────────────────────────────────────────────────────

    private void ComposeConceptos(IContainer container)
    {
        container.Table(t =>
        {
            t.ColumnsDefinition(c =>
            {
                c.ConstantColumn(80); // CLAVE PROD/SERV
                c.ConstantColumn(50);  // CANTIDAD
                c.ConstantColumn(80);  // UNIDAD
                c.RelativeColumn();    // DESCRIPCIÓN — fills remaining space (~145pt)
                c.ConstantColumn(70);  // VALOR UNITARIO
                c.ConstantColumn(70);  // IMPUESTO
                c.ConstantColumn(70);  // IMPORTE
            });

            t.Header(h =>
            {
                h.Cell().TH("CLAVE SERVICIO");
                h.Cell().TH("CANTIDAD");
                h.Cell().TH("UNIDAD");
                h.Cell().TH("DESCRIPCIÓN");
                h.Cell().TH("VALOR UNITARIO");
                h.Cell().TH("IMPUESTO (IVA)");
                h.Cell().TH("IMPORTE");
            });

            foreach (var item in _d.LineItems)
            {
                var unitDisplay = string.IsNullOrWhiteSpace(item.Unit)
                    ? item.UnitCode
                    : $"{item.UnitCode} - {item.Unit}";

                t.Cell().TD().Text(item.ProductServiceCode);
                t.Cell().TD().Text(FormatQuantity(item.Quantity));
                t.Cell().TD().DefaultTextStyle(s => s.FontSize(SmallFont)).Text(unitDisplay);
                t.Cell().TD().Text(item.Description);
                t.Cell().TD().Text($"${FormatMoney(item.UnitValue)}");
                t.Cell().TD().DefaultTextStyle(s => s.FontSize(SmallFont)).Text(BuildTaxText(item.Taxes));
                t.Cell().TD().Text($"${FormatMoney(item.Amount)}");
            }
        });
    }

    // ─── Totals ───────────────────────────────────────────────────────────────

    private void ComposeTotals(IContainer container)
    {
        var totalWords = SpanishAmountWords.Convert(_d.Total);

        var ivaTax = _d.InvoiceTaxes
            .FirstOrDefault(t => t.IsTransfer && t.TaxCode == "002");

        var ivaTransferred = _d.InvoiceTaxes
            .Where(t => t.IsTransfer && t.TaxCode == "002")
            .Sum(t => t.Amount ?? 0m);

        var ivaRateLabel = ivaTax?.Rate is not null
            ? $"IMPUESTOS TRASLADADOS IVA {ivaTax.Rate.Value * 100m:F2}%"
            : "I.V.A.";

        var isrRetained = _d.InvoiceTaxes
            .Where(t => !t.IsTransfer && t.TaxCode == "001")
            .Sum(t => t.Amount ?? 0m);

        var ivaRetained = _d.InvoiceTaxes
            .Where(t => !t.IsTransfer && t.TaxCode == "002")
            .Sum(t => t.Amount ?? 0m);

        var paymentScheme = !string.IsNullOrWhiteSpace(_d.PaymentSchemeCode)
            ? $"{CfdiCatalogs.PaymentSchemeName(_d.PaymentSchemeCode)} ({_d.PaymentSchemeCode})"
            : "-";

        var paymentMethod = !string.IsNullOrWhiteSpace(_d.PaymentMethodCode)
            ? $"{CfdiCatalogs.PaymentMethodName(_d.PaymentMethodCode)} ({_d.PaymentMethodCode})"
            : "-";

        container.Table(t =>
        {
            t.ColumnsDefinition(c =>
            {
                c.RelativeColumn(12);
                c.RelativeColumn(35);
                c.RelativeColumn(10);
                c.RelativeColumn(12);
            });

            // Row 1: Total con Letra | words | SubTotal | amount
            t.Cell().TH("TOTAL CON LETRA");
            t.Cell().TD().DefaultTextStyle(s => s.FontSize(SmallFont)).Text(totalWords);
            t.Cell().TH("SubTotal");
            t.Cell().TD().AlignRight().Text($"${FormatMoney(_d.SubTotal)}");

            // Row 2: Moneda | currency | IVA | amount
            t.Cell().TH("MONEDA");
            t.Cell().TD().AlignCenter().Text(CfdiCatalogs.CurrencyName(_d.Currency));
            t.Cell().TH(ivaRateLabel);
            t.Cell().TD().AlignRight().Text($"${FormatMoney(ivaTransferred)}");

            // Optional retention row
            if (isrRetained > 0 || ivaRetained > 0)
            {
                var retLabel = isrRetained > 0 ? "ISR Retenido" : "IVA Retenido";
                var retAmount = isrRetained > 0 ? isrRetained : ivaRetained;

                t.Cell().TH("MÉTODO DE PAGO");
                t.Cell().TD().DefaultTextStyle(s => s.FontSize(SmallFont)).Text(paymentScheme);
                t.Cell().TH(retLabel);
                t.Cell().TD().AlignRight().Text($"${FormatMoney(retAmount)}");
            }
            else
            {
                t.Cell().TH("MÉTODO DE PAGO");
                t.Cell().TD().DefaultTextStyle(s => s.FontSize(SmallFont)).Text(paymentScheme);
                t.Cell().EmptyTD();
                t.Cell().EmptyTD();
            }

            // Last row: Forma de pago | value | Total | amount
            t.Cell().TH("FORMA DE PAGO");
            t.Cell().TD().DefaultTextStyle(s => s.FontSize(SmallFont)).Text(paymentMethod);
            t.Cell().TH("Total");
            t.Cell().TD().AlignRight().Text(t2 =>
                t2.Span($"${FormatMoney(_d.Total)}").Bold());
        });
    }

    // ─── Seals + QR ──────────────────────────────────────────────────────────

    private void ComposeSealsAndQr(IContainer container)
    {
        var qrBytes = GenerateQrCodePng(_qrUrl);

        container.Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text(t => t.Span("Sello del Emisor").Bold().FontSize(DataFont));
                col.Item().PaddingTop(1)
                    .DefaultTextStyle(s => s.FontSize(SealFont).FontFamily("Courier New"))
                    .Text(_d.CfdiSeal);

                col.Item().PaddingTop(5).Text(t => t.Span("Sello del SAT").Bold().FontSize(DataFont));
                col.Item().PaddingTop(1)
                    .DefaultTextStyle(s => s.FontSize(SealFont).FontFamily("Courier New"))
                    .Text(_d.SatSeal);
            });

            row.ConstantItem(90).PaddingLeft(6).Width(80).Height(80).Image(qrBytes);
        });
    }

    private void ComposeCadenaOriginal(IContainer container)
    {
        container.Column(col =>
        {
            col.Item().Text(t =>
                t.Span("Cadena Original del complemento de certificación digital del SAT")
                    .Bold().FontSize(DataFont));
            col.Item().PaddingTop(1)
                .DefaultTextStyle(s => s.FontSize(SealFont).FontFamily("Courier New"))
                .Text(_cadenaOriginal);
        });
    }

    // ─── Footer ───────────────────────────────────────────────────────────────

    private void ComposeFooter(IContainer container)
    {
        container.Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().AlignBottom().Column(inner =>
                {
                    if (!string.IsNullOrWhiteSpace(_branding.Phone))
                    {
                        inner.Item().Text(t => t.Span(_branding.Phone).FontSize(DataFont));
                    }
                    if (!string.IsNullOrWhiteSpace(_branding.Email))
                    {
                        inner.Item().Text(t =>
                            t.Span(_branding.Email!.ToUpperInvariant()).FontSize(DataFont));
                    }
                    if (!string.IsNullOrWhiteSpace(_branding.Address))
                    {
                        inner.Item().Text(t =>
                            t.Span(_branding.Address!.ToUpperInvariant()).FontSize(DataFont));
                    }
                    inner.Item().Text(t =>
                        t.Span($"{_d.IssuerTaxRegimeCode} - {CfdiCatalogs.TaxRegimeName(_d.IssuerTaxRegimeCode)}")
                            .FontSize(DataFont));
                });

                if (_bottomLogo is not null)
                {
                    row.ConstantItem(220).AlignMiddle().Image(_bottomLogo).FitArea();
                }
            });

            col.Item().PaddingTop(3).Row(row =>
            {
                row.RelativeItem().Text(t =>
                {
                    t.Span("Este documento es una representación impresa de un CFDI.")
                        .FontSize(SmallFont).Italic();
                    if (!string.IsNullOrWhiteSpace(_d.PaymentSchemeCode))
                    {
                        t.Span("  Efectos Fiscales al Pago.").FontSize(SmallFont).Italic();
                    }
                });
                row.AutoItem().Text(t =>
                {
                    t.Span("Página ").FontSize(SmallFont);
                    t.CurrentPageNumber().FontSize(SmallFont);
                    t.Span(" de ").FontSize(SmallFont);
                    t.TotalPages().FontSize(SmallFont);
                });
            });
        });
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static string FormatMoney(decimal value) =>
        value.ToString("N2", CultureInfo.InvariantCulture);

    private static string FormatQuantity(decimal value) =>
        value == Math.Truncate(value)
            ? ((long)value).ToString(CultureInfo.InvariantCulture)
            : value.ToString("G", CultureInfo.InvariantCulture);

    private static string BuildTaxText(IReadOnlyList<CfdiItemTax> taxes)
    {
        if (taxes.Count == 0)
        {
            return string.Empty;
        }
        var sb = new StringBuilder();
        foreach (var tax in taxes)
        {
            if (sb.Length > 0)
            {
                sb.Append('\n');
            }
            var name = CfdiCatalogs.TaxName(tax.TaxCode);
            if (tax.Rate.HasValue && tax.Amount.HasValue)
            {
                var rate = tax.Rate.Value.ToString("F6", CultureInfo.InvariantCulture);
                var amount = FormatMoney(tax.Amount.Value);
                sb.Append(CultureInfo.InvariantCulture,
                    $"${amount}");
            }
            else
            {
                sb.Append(CultureInfo.InvariantCulture, $"{tax.TaxCode} - {name} (Exento)");
            }
        }
        return sb.ToString();
    }

    private static string BuildQrUrl(CfdiPdfData data)
    {
        var lastEight = data.CfdiSeal.Length >= 8 ? data.CfdiSeal[^8..] : data.CfdiSeal;
        return "https://verificacfdi.facturaelectronica.sat.gob.mx/default.aspx" +
               $"?id={data.FolioFiscal}" +
               $"&re={Uri.EscapeDataString(data.IssuerTaxId)}" +
               $"&rr={Uri.EscapeDataString(data.ReceiverTaxId)}" +
               $"&tt={data.Total.ToString("F6", CultureInfo.InvariantCulture)}" +
               $"&fe={Uri.EscapeDataString(lastEight)}";
    }

    private static string BuildCadenaOriginal(CfdiPdfData data)
    {
        var fecha = data.StampedAt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        return $"||1.1|{data.FolioFiscal.ToString().ToUpperInvariant()}|{fecha}|{data.CertifierTaxId}" +
               $"|{data.CfdiSealInTimbre}|{data.CertifierCertNo}||";
    }

    private static byte[] GenerateQrCodePng(string content)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        using var qrCode = new PngByteQRCode(qrData);
        return qrCode.GetGraphic(4);
    }
}

// ─── Cell style helpers ───────────────────────────────────────────────────────

file static class CfdiCellStyles
{
    private const string GrayHeader = "#D9D9D9";
    private const string BorderGray = "#808080";

    /// <summary>Header cell: light gray background, dark bold centered text.</summary>
    internal static void TH(this IContainer cell, string label) =>
        cell.Background(GrayHeader)
            .Border(0.5f).BorderColor(BorderGray)
            .Padding(4)
            .AlignCenter()
            .Text(t => t.Span(label).FontColor(Colors.Black).Bold().FontSize(6.5f));

    /// <summary>Data cell: white background, bordered, centered.</summary>
    internal static IContainer TD(this IContainer cell) =>
        cell.Background(Colors.White).Border(0.5f).BorderColor(BorderGray).Padding(4).AlignCenter();

    /// <summary>Empty data cell (no content).</summary>
    internal static void EmptyTD(this IContainer cell) =>
        cell.Background(Colors.White).Border(0.5f).BorderColor(BorderGray).Padding(4).Text(" ");
}
