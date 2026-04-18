using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace InvoiceImporter.Features.Invoices.Import;

internal static class CfdiXmlParser
{
    private static readonly XNamespace Cfdi = "http://www.sat.gob.mx/cfd/4";
    private static readonly XNamespace Tfd = "http://www.sat.gob.mx/TimbreFiscalDigital";

    internal static CfdiInvoiceData Parse(byte[] xmlContent)
    {
        var doc = XDocument.Parse(Encoding.UTF8.GetString(xmlContent));

        var comprobante = doc.Element(Cfdi + "Comprobante")
            ?? throw new InvalidOperationException("Missing cfdi:Comprobante element.");

        var receptor = comprobante.Element(Cfdi + "Receptor")
            ?? throw new InvalidOperationException("Missing cfdi:Receptor element.");

        var timbre = comprobante
            .Element(Cfdi + "Complemento")
            ?.Element(Tfd + "TimbreFiscalDigital")
            ?? throw new InvalidOperationException("Missing tfd:TimbreFiscalDigital element.");

        return new CfdiInvoiceData(
            CfdiVersion: Attr(comprobante, "Version"),
            IssuedAt: ParseUtc(Attr(comprobante, "Fecha")),
            PaymentMethod: Attr(comprobante, "FormaPago"),
            PaymentSchemeCode: Attr(comprobante, "MetodoPago"),
            SubTotal: decimal.Parse(Attr(comprobante, "SubTotal"), CultureInfo.InvariantCulture),
            Total: decimal.Parse(Attr(comprobante, "Total"), CultureInfo.InvariantCulture),
            Currency: Attr(comprobante, "Moneda"),
            VoucherTypeCode: Attr(comprobante, "TipoDeComprobante"),
            IssuePostalCode: Attr(comprobante, "LugarExpedicion"),
            ReceiverTaxId: Attr(receptor, "Rfc"),
            ReceiverName: Attr(receptor, "Nombre"),
            ReceiverPostalCode: Attr(receptor, "DomicilioFiscalReceptor"),
            ReceiverTaxRegime: Attr(receptor, "RegimenFiscalReceptor"),
            CfdiUsage: Attr(receptor, "UsoCFDI"),
            FolioFiscal: Guid.Parse(Attr(timbre, "UUID")),
            StampedAt: ParseUtc(Attr(timbre, "FechaTimbrado")));
    }

    internal static CfdiPdfData ParseForPdf(byte[] xmlContent)
    {
        var doc = XDocument.Parse(Encoding.UTF8.GetString(xmlContent));

        var comprobante = doc.Element(Cfdi + "Comprobante")
            ?? throw new InvalidOperationException("Missing cfdi:Comprobante element.");

        var emisor = comprobante.Element(Cfdi + "Emisor")
            ?? throw new InvalidOperationException("Missing cfdi:Emisor element.");

        var receptor = comprobante.Element(Cfdi + "Receptor")
            ?? throw new InvalidOperationException("Missing cfdi:Receptor element.");

        var timbre = comprobante
            .Element(Cfdi + "Complemento")
            ?.Element(Tfd + "TimbreFiscalDigital")
            ?? throw new InvalidOperationException("Missing tfd:TimbreFiscalDigital element.");

        var lineItems = (comprobante.Element(Cfdi + "Conceptos") ?? comprobante)
            .Elements(Cfdi + "Concepto")
            .Select(ParseLineItem)
            .ToList();

        var impuestosEl = comprobante.Element(Cfdi + "Impuestos");
        var invoiceTaxes = ParseInvoiceTaxes(impuestosEl);

        return new CfdiPdfData(
            CfdiVersion: Attr(comprobante, "Version"),
            Serie: comprobante.Attribute("Serie")?.Value,
            Folio: comprobante.Attribute("Folio")?.Value,
            IssuedAt: ParseUtc(Attr(comprobante, "Fecha")),
            PaymentMethodCode: comprobante.Attribute("FormaPago")?.Value ?? string.Empty,
            NoCertificado: Attr(comprobante, "NoCertificado"),
            SubTotal: decimal.Parse(Attr(comprobante, "SubTotal"), CultureInfo.InvariantCulture),
            Discount: ParseOptionalDecimal(comprobante.Attribute("Descuento")?.Value),
            Currency: Attr(comprobante, "Moneda"),
            ExchangeRate: ParseOptionalDecimal(comprobante.Attribute("TipoCambio")?.Value),
            Total: decimal.Parse(Attr(comprobante, "Total"), CultureInfo.InvariantCulture),
            VoucherTypeCode: Attr(comprobante, "TipoDeComprobante"),
            ExportCode: comprobante.Attribute("Exportacion")?.Value ?? "01",
            PaymentSchemeCode: comprobante.Attribute("MetodoPago")?.Value ?? string.Empty,
            IssuePostalCode: Attr(comprobante, "LugarExpedicion"),
            CfdiSeal: Attr(comprobante, "Sello"),
            IssuerTaxId: Attr(emisor, "Rfc"),
            IssuerName: Attr(emisor, "Nombre"),
            IssuerTaxRegimeCode: Attr(emisor, "RegimenFiscal"),
            ReceiverTaxId: Attr(receptor, "Rfc"),
            ReceiverName: Attr(receptor, "Nombre"),
            ReceiverPostalCode: Attr(receptor, "DomicilioFiscalReceptor"),
            ReceiverTaxRegimeCode: Attr(receptor, "RegimenFiscalReceptor"),
            CfdiUsageCode: Attr(receptor, "UsoCFDI"),
            LineItems: lineItems,
            TotalTransferredTaxes: ParseOptionalDecimal(impuestosEl?.Attribute("TotalImpuestosTrasladados")?.Value),
            TotalWithheldTaxes: ParseOptionalDecimal(impuestosEl?.Attribute("TotalImpuestosRetenidos")?.Value),
            InvoiceTaxes: invoiceTaxes,
            FolioFiscal: Guid.Parse(Attr(timbre, "UUID")),
            StampedAt: ParseUtc(Attr(timbre, "FechaTimbrado")),
            CertifierTaxId: Attr(timbre, "RfcProvCertif"),
            CertifierCertNo: Attr(timbre, "NoCertificadoSAT"),
            CfdiSealInTimbre: Attr(timbre, "SelloCFD"),
            SatSeal: Attr(timbre, "SelloSAT"));
    }

    private static CfdiLineItem ParseLineItem(XElement concepto)
    {
        var impuestosEl = concepto.Element(Cfdi + "Impuestos");
        var taxes = new List<CfdiItemTax>();

        if (impuestosEl is not null)
        {
            taxes.AddRange(impuestosEl
                .Elements(Cfdi + "Traslados")
                .Elements(Cfdi + "Traslado")
                .Select(t => ParseItemTax(t, isTransfer: true)));

            taxes.AddRange(impuestosEl
                .Elements(Cfdi + "Retenciones")
                .Elements(Cfdi + "Retencion")
                .Select(t => ParseItemTax(t, isTransfer: false)));
        }

        return new CfdiLineItem(
            ProductServiceCode: Attr(concepto, "ClaveProdServ"),
            ItemNumber: concepto.Attribute("NoIdentificacion")?.Value,
            Quantity: decimal.Parse(Attr(concepto, "Cantidad"), CultureInfo.InvariantCulture),
            UnitCode: Attr(concepto, "ClaveUnidad"),
            Unit: concepto.Attribute("Unidad")?.Value,
            Description: Attr(concepto, "Descripcion"),
            UnitValue: decimal.Parse(Attr(concepto, "ValorUnitario"), CultureInfo.InvariantCulture),
            Amount: decimal.Parse(Attr(concepto, "Importe"), CultureInfo.InvariantCulture),
            Discount: ParseOptionalDecimal(concepto.Attribute("Descuento")?.Value),
            TaxObjectCode: concepto.Attribute("ObjetoImp")?.Value ?? "02",
            Taxes: taxes);
    }

    private static CfdiItemTax ParseItemTax(XElement el, bool isTransfer) =>
        new(
            IsTransfer: isTransfer,
            Base: decimal.Parse(Attr(el, "Base"), CultureInfo.InvariantCulture),
            TaxCode: Attr(el, "Impuesto"),
            TaxFactor: Attr(el, "TipoFactor"),
            Rate: ParseOptionalDecimal(el.Attribute("TasaOCuota")?.Value),
            Amount: ParseOptionalDecimal(el.Attribute("Importe")?.Value));

    private static List<CfdiInvoiceTax> ParseInvoiceTaxes(XElement? impuestosEl)
    {
        if (impuestosEl is null)
        {
            return [];
        }

        var taxes = new List<CfdiInvoiceTax>();

        taxes.AddRange(impuestosEl
            .Elements(Cfdi + "Traslados")
            .Elements(Cfdi + "Traslado")
            .Select(t => new CfdiInvoiceTax(
                IsTransfer: true,
                Base: decimal.Parse(Attr(t, "Base"), CultureInfo.InvariantCulture),
                TaxCode: Attr(t, "Impuesto"),
                TaxFactor: Attr(t, "TipoFactor"),
                Rate: ParseOptionalDecimal(t.Attribute("TasaOCuota")?.Value),
                Amount: ParseOptionalDecimal(t.Attribute("Importe")?.Value))));

        taxes.AddRange(impuestosEl
            .Elements(Cfdi + "Retenciones")
            .Elements(Cfdi + "Retencion")
            .Select(t => new CfdiInvoiceTax(
                IsTransfer: false,
                Base: decimal.Parse(Attr(t, "Base"), CultureInfo.InvariantCulture),
                TaxCode: Attr(t, "Impuesto"),
                TaxFactor: Attr(t, "TipoFactor"),
                Rate: ParseOptionalDecimal(t.Attribute("TasaOCuota")?.Value),
                Amount: ParseOptionalDecimal(t.Attribute("Importe")?.Value))));

        return taxes;
    }

    private static DateTime ParseUtc(string value) =>
        DateTime.SpecifyKind(DateTime.Parse(value, CultureInfo.InvariantCulture), DateTimeKind.Utc);

    private static decimal? ParseOptionalDecimal(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : decimal.Parse(value, CultureInfo.InvariantCulture);

    private static string Attr(XElement element, string name) =>
        element.Attribute(name)?.Value
        ?? throw new InvalidOperationException(
            $"Missing required attribute '{name}' on <{element.Name.LocalName}>.");
}
