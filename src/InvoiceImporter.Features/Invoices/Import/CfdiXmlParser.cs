using System.Globalization;
using System.Xml.Linq;

namespace InvoiceImporter.Features.Invoices.Import;

internal static class CfdiXmlParser
{
    private static readonly XNamespace Cfdi4 = "http://www.sat.gob.mx/cfd/4";
    private static readonly XNamespace Cfdi3 = "http://www.sat.gob.mx/cfd/3";
    private static readonly XNamespace Tfd = "http://www.sat.gob.mx/TimbreFiscalDigital";

    // ── Public entry points ───────────────────────────────────────────────────

    internal static CfdiInvoiceData Parse(byte[] xmlContent)
    {
        using var stream = new MemoryStream(xmlContent);
        var doc = XDocument.Load(stream);
        var (comprobante, ns, version) = DetectVersion(doc);

        var receptor = comprobante.Element(ns + "Receptor")
            ?? throw new InvalidOperationException("Missing Receptor element.");

        var timbre = comprobante
            .Element(ns + "Complemento")
            ?.Element(Tfd + "TimbreFiscalDigital")
            ?? throw new InvalidOperationException("Missing tfd:TimbreFiscalDigital element.");

        return version.StartsWith("3.2", StringComparison.OrdinalIgnoreCase)
            ? ParseV32(comprobante, receptor, timbre)
            : ParseV33OrV4(comprobante, receptor, timbre);
    }

    internal static CfdiPdfData ParseForPdf(byte[] xmlContent)
    {
        using var stream = new MemoryStream(xmlContent);
        var doc = XDocument.Load(stream);
        var (comprobante, ns, version) = DetectVersion(doc);

        var emisor = comprobante.Element(ns + "Emisor")
            ?? throw new InvalidOperationException("Missing Emisor element.");

        var receptor = comprobante.Element(ns + "Receptor")
            ?? throw new InvalidOperationException("Missing Receptor element.");

        var timbre = comprobante
            .Element(ns + "Complemento")
            ?.Element(Tfd + "TimbreFiscalDigital")
            ?? throw new InvalidOperationException("Missing tfd:TimbreFiscalDigital element.");

        return version.StartsWith("3.2", StringComparison.OrdinalIgnoreCase)
            ? ParseForPdfV32(comprobante, emisor, receptor, timbre, ns)
            : ParseForPdfV33OrV4(comprobante, emisor, receptor, timbre, ns);
    }

    // ── Version detection ─────────────────────────────────────────────────────

    private static (XElement Comprobante, XNamespace Ns, string Version) DetectVersion(XDocument doc)
    {
        var el4 = doc.Element(Cfdi4 + "Comprobante");
        if (el4 is not null)
        {
            return (el4, Cfdi4, el4.Attribute("Version")?.Value ?? "4.0");
        }

        var el3 = doc.Element(Cfdi3 + "Comprobante");
        if (el3 is not null)
        {
            // 3.3 uses PascalCase "Version"; 3.2 uses lowercase "version"
            var version = el3.Attribute("Version")?.Value
                       ?? el3.Attribute("version")?.Value
                       ?? "3.3";
            return (el3, Cfdi3, version);
        }

        throw new InvalidOperationException("Unknown CFDI version or missing cfdi:Comprobante element.");
    }

    // ── CFDI 3.2 ─────────────────────────────────────────────────────────────

    private static CfdiInvoiceData ParseV32(XElement comprobante, XElement receptor, XElement timbre)
    {
        // PaymentMethod and IssuePostalCode are free-form text in 3.2 (not catalog codes);
        // store empty to satisfy the short varchar columns sized for 3.3+ catalog codes.
        return new CfdiInvoiceData(
            CfdiVersion: comprobante.Attribute("version")?.Value ?? "3.2",
            IssuedAt: ParseUtc(Attr(comprobante, "fecha")),
            PaymentMethod: string.Empty,
            PaymentSchemeCode: MapV32PaymentScheme(comprobante.Attribute("metodoDePago")?.Value),
            SubTotal: ParseDecimal(Attr(comprobante, "subTotal")),
            Total: ParseDecimal(Attr(comprobante, "total")),
            Currency: comprobante.Attribute("Moneda")?.Value ?? "MXN",
            VoucherTypeCode: MapV32VoucherType(comprobante.Attribute("tipoDeComprobante")?.Value),
            IssuePostalCode: string.Empty,
            ReceiverTaxId: Attr(receptor, "rfc"),
            ReceiverName: Attr(receptor, "nombre"),
            ReceiverPostalCode: string.Empty,
            ReceiverTaxRegime: string.Empty,
            CfdiUsage: string.Empty,
            FolioFiscal: Guid.Parse(Attr(timbre, "UUID")),
            StampedAt: ParseUtc(Attr(timbre, "FechaTimbrado")));
    }

    private static CfdiPdfData ParseForPdfV32(
        XElement comprobante, XElement emisor, XElement receptor, XElement timbre, XNamespace ns)
    {
        var subTotal = ParseDecimal(Attr(comprobante, "subTotal"));
        var impuestosEl = comprobante.Element(ns + "Impuestos");
        var invoiceTaxes = ParseInvoiceTaxesV32(impuestosEl, ns, subTotal);

        return new CfdiPdfData(
            CfdiVersion: comprobante.Attribute("version")?.Value ?? "3.2",
            Serie: comprobante.Attribute("serie")?.Value,
            Folio: comprobante.Attribute("folio")?.Value,
            IssuedAt: ParseUtc(Attr(comprobante, "fecha")),
            PaymentMethodCode: comprobante.Attribute("formaDePago")?.Value ?? string.Empty,
            NoCertificado: comprobante.Attribute("noCertificado")?.Value ?? string.Empty,
            SubTotal: subTotal,
            Discount: ParseOptionalDecimal(comprobante.Attribute("descuento")?.Value),
            Currency: comprobante.Attribute("Moneda")?.Value ?? "MXN",
            ExchangeRate: ParseOptionalDecimal(comprobante.Attribute("TipoCambio")?.Value),
            Total: ParseDecimal(Attr(comprobante, "total")),
            VoucherTypeCode: MapV32VoucherType(comprobante.Attribute("tipoDeComprobante")?.Value),
            ExportCode: "01",
            PaymentSchemeCode: MapV32PaymentScheme(comprobante.Attribute("metodoDePago")?.Value),
            IssuePostalCode: comprobante.Attribute("LugarExpedicion")?.Value ?? string.Empty,
            CfdiSeal: comprobante.Attribute("sello")?.Value ?? string.Empty,
            IssuerTaxId: emisor.Attribute("rfc")?.Value ?? string.Empty,
            IssuerName: emisor.Attribute("nombre")?.Value ?? string.Empty,
            IssuerTaxRegimeCode: emisor.Element(ns + "RegimenFiscal")?.Attribute("Regimen")?.Value ?? string.Empty,
            ReceiverTaxId: receptor.Attribute("rfc")?.Value ?? string.Empty,
            ReceiverName: receptor.Attribute("nombre")?.Value ?? string.Empty,
            ReceiverPostalCode: string.Empty,
            ReceiverTaxRegimeCode: string.Empty,
            CfdiUsageCode: string.Empty,
            LineItems: ParseLineItemsV32(comprobante, ns),
            TotalTransferredTaxes: ParseOptionalDecimal(impuestosEl?.Attribute("totalImpuestosTrasladados")?.Value),
            TotalWithheldTaxes: ParseOptionalDecimal(impuestosEl?.Attribute("totalImpuestosRetenidos")?.Value),
            InvoiceTaxes: invoiceTaxes,
            FolioFiscal: Guid.Parse(Attr(timbre, "UUID")),
            StampedAt: ParseUtc(Attr(timbre, "FechaTimbrado")),
            CertifierTaxId: string.Empty,
            CertifierCertNo: timbre.Attribute("noCertificadoSAT")?.Value ?? string.Empty,
            CfdiSealInTimbre: timbre.Attribute("selloCFD")?.Value ?? string.Empty,
            SatSeal: timbre.Attribute("selloSAT")?.Value ?? string.Empty);
    }

    private static List<CfdiLineItem> ParseLineItemsV32(XElement comprobante, XNamespace ns)
    {
        return (comprobante.Element(ns + "Conceptos") ?? comprobante)
            .Elements(ns + "Concepto")
            .Select(c => new CfdiLineItem(
                ProductServiceCode: string.Empty,
                ItemNumber: c.Attribute("noIdentificacion")?.Value,
                Quantity: ParseDecimal(Attr(c, "cantidad")),
                UnitCode: string.Empty,
                Unit: c.Attribute("unidad")?.Value,
                Description: Attr(c, "descripcion"),
                UnitValue: ParseDecimal(Attr(c, "valorUnitario")),
                Amount: ParseDecimal(Attr(c, "importe")),
                Discount: ParseOptionalDecimal(c.Attribute("descuento")?.Value),
                TaxObjectCode: "02",
                Taxes: []))
            .ToList();
    }

    private static List<CfdiInvoiceTax> ParseInvoiceTaxesV32(XElement? impuestosEl, XNamespace ns, decimal subTotal)
    {
        if (impuestosEl is null)
        {
            return [];
        }

        var taxes = new List<CfdiInvoiceTax>();

        taxes.AddRange(impuestosEl
            .Elements(ns + "Traslados")
            .Elements(ns + "Traslado")
            .Select(t => new CfdiInvoiceTax(
                IsTransfer: true,
                Base: subTotal,
                TaxCode: MapV32TaxCode(t.Attribute("impuesto")?.Value),
                TaxFactor: "Tasa",
                Rate: ParseV32TaxRate(t.Attribute("tasa")?.Value),
                Amount: ParseOptionalDecimal(t.Attribute("importe")?.Value))));

        taxes.AddRange(impuestosEl
            .Elements(ns + "Retenciones")
            .Elements(ns + "Retencion")
            .Select(t => new CfdiInvoiceTax(
                IsTransfer: false,
                Base: subTotal,
                TaxCode: MapV32TaxCode(t.Attribute("impuesto")?.Value),
                TaxFactor: "Tasa",
                Rate: ParseV32TaxRate(t.Attribute("tasa")?.Value),
                Amount: ParseOptionalDecimal(t.Attribute("importe")?.Value))));

        return taxes;
    }

    // ── CFDI 3.3 / 4.0 ───────────────────────────────────────────────────────

    private static CfdiInvoiceData ParseV33OrV4(XElement comprobante, XElement receptor, XElement timbre)
    {
        return new CfdiInvoiceData(
            CfdiVersion: Attr(comprobante, "Version"),
            IssuedAt: ParseUtc(Attr(comprobante, "Fecha")),
            PaymentMethod: comprobante.Attribute("FormaPago")?.Value ?? string.Empty,
            PaymentSchemeCode: comprobante.Attribute("MetodoPago")?.Value ?? "PUE",
            SubTotal: ParseDecimal(Attr(comprobante, "SubTotal")),
            Total: ParseDecimal(Attr(comprobante, "Total")),
            Currency: Attr(comprobante, "Moneda"),
            VoucherTypeCode: Attr(comprobante, "TipoDeComprobante"),
            IssuePostalCode: Attr(comprobante, "LugarExpedicion"),
            ReceiverTaxId: Attr(receptor, "Rfc"),
            ReceiverName: Attr(receptor, "Nombre"),
            ReceiverPostalCode: receptor.Attribute("DomicilioFiscalReceptor")?.Value ?? string.Empty,
            ReceiverTaxRegime: receptor.Attribute("RegimenFiscalReceptor")?.Value ?? string.Empty,
            CfdiUsage: receptor.Attribute("UsoCFDI")?.Value ?? string.Empty,
            FolioFiscal: Guid.Parse(Attr(timbre, "UUID")),
            StampedAt: ParseUtc(Attr(timbre, "FechaTimbrado")));
    }

    private static CfdiPdfData ParseForPdfV33OrV4(
        XElement comprobante, XElement emisor, XElement receptor, XElement timbre, XNamespace ns)
    {
        var lineItems = (comprobante.Element(ns + "Conceptos") ?? comprobante)
            .Elements(ns + "Concepto")
            .Select(c => ParseLineItem(c, ns))
            .ToList();

        var impuestosEl = comprobante.Element(ns + "Impuestos");
        var invoiceTaxes = ParseInvoiceTaxes(impuestosEl, ns);

        return new CfdiPdfData(
            CfdiVersion: Attr(comprobante, "Version"),
            Serie: comprobante.Attribute("Serie")?.Value,
            Folio: comprobante.Attribute("Folio")?.Value,
            IssuedAt: ParseUtc(Attr(comprobante, "Fecha")),
            PaymentMethodCode: comprobante.Attribute("FormaPago")?.Value ?? string.Empty,
            NoCertificado: Attr(comprobante, "NoCertificado"),
            SubTotal: ParseDecimal(Attr(comprobante, "SubTotal")),
            Discount: ParseOptionalDecimal(comprobante.Attribute("Descuento")?.Value),
            Currency: Attr(comprobante, "Moneda"),
            ExchangeRate: ParseOptionalDecimal(comprobante.Attribute("TipoCambio")?.Value),
            Total: ParseDecimal(Attr(comprobante, "Total")),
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
            ReceiverPostalCode: receptor.Attribute("DomicilioFiscalReceptor")?.Value ?? string.Empty,
            ReceiverTaxRegimeCode: receptor.Attribute("RegimenFiscalReceptor")?.Value ?? string.Empty,
            CfdiUsageCode: receptor.Attribute("UsoCFDI")?.Value ?? string.Empty,
            LineItems: lineItems,
            TotalTransferredTaxes: ParseOptionalDecimal(impuestosEl?.Attribute("TotalImpuestosTrasladados")?.Value),
            TotalWithheldTaxes: ParseOptionalDecimal(impuestosEl?.Attribute("TotalImpuestosRetenidos")?.Value),
            InvoiceTaxes: invoiceTaxes,
            FolioFiscal: Guid.Parse(Attr(timbre, "UUID")),
            StampedAt: ParseUtc(Attr(timbre, "FechaTimbrado")),
            CertifierTaxId: timbre.Attribute("RfcProvCertif")?.Value ?? string.Empty,
            CertifierCertNo: Attr(timbre, "NoCertificadoSAT"),
            CfdiSealInTimbre: Attr(timbre, "SelloCFD"),
            SatSeal: Attr(timbre, "SelloSAT"));
    }

    private static CfdiLineItem ParseLineItem(XElement concepto, XNamespace ns)
    {
        var impuestosEl = concepto.Element(ns + "Impuestos");
        var taxes = new List<CfdiItemTax>();

        if (impuestosEl is not null)
        {
            taxes.AddRange(impuestosEl
                .Elements(ns + "Traslados")
                .Elements(ns + "Traslado")
                .Select(t => ParseItemTax(t, isTransfer: true)));

            taxes.AddRange(impuestosEl
                .Elements(ns + "Retenciones")
                .Elements(ns + "Retencion")
                .Select(t => ParseItemTax(t, isTransfer: false)));
        }

        return new CfdiLineItem(
            ProductServiceCode: Attr(concepto, "ClaveProdServ"),
            ItemNumber: concepto.Attribute("NoIdentificacion")?.Value,
            Quantity: ParseDecimal(Attr(concepto, "Cantidad")),
            UnitCode: Attr(concepto, "ClaveUnidad"),
            Unit: concepto.Attribute("Unidad")?.Value,
            Description: Attr(concepto, "Descripcion"),
            UnitValue: ParseDecimal(Attr(concepto, "ValorUnitario")),
            Amount: ParseDecimal(Attr(concepto, "Importe")),
            Discount: ParseOptionalDecimal(concepto.Attribute("Descuento")?.Value),
            TaxObjectCode: concepto.Attribute("ObjetoImp")?.Value ?? "02",
            Taxes: taxes);
    }

    private static CfdiItemTax ParseItemTax(XElement el, bool isTransfer) =>
        new(
            IsTransfer: isTransfer,
            Base: ParseDecimal(Attr(el, "Base")),
            TaxCode: Attr(el, "Impuesto"),
            TaxFactor: Attr(el, "TipoFactor"),
            Rate: ParseOptionalDecimal(el.Attribute("TasaOCuota")?.Value),
            Amount: ParseOptionalDecimal(el.Attribute("Importe")?.Value));

    private static List<CfdiInvoiceTax> ParseInvoiceTaxes(XElement? impuestosEl, XNamespace ns)
    {
        if (impuestosEl is null)
        {
            return [];
        }

        var taxes = new List<CfdiInvoiceTax>();

        taxes.AddRange(impuestosEl
            .Elements(ns + "Traslados")
            .Elements(ns + "Traslado")
            .Select(t => new CfdiInvoiceTax(
                IsTransfer: true,
                Base: ParseOptionalDecimal(t.Attribute("Base")?.Value),
                TaxCode: Attr(t, "Impuesto"),
                TaxFactor: Attr(t, "TipoFactor"),
                Rate: ParseOptionalDecimal(t.Attribute("TasaOCuota")?.Value),
                Amount: ParseOptionalDecimal(t.Attribute("Importe")?.Value))));

        taxes.AddRange(impuestosEl
            .Elements(ns + "Retenciones")
            .Elements(ns + "Retencion")
            .Select(t => new CfdiInvoiceTax(
                IsTransfer: false,
                Base: ParseOptionalDecimal(t.Attribute("Base")?.Value),
                TaxCode: Attr(t, "Impuesto"),
                TaxFactor: Attr(t, "TipoFactor"),
                Rate: ParseOptionalDecimal(t.Attribute("TasaOCuota")?.Value),
                Amount: ParseOptionalDecimal(t.Attribute("Importe")?.Value))));

        return taxes;
    }

    // ── CFDI 3.2 value mappers ────────────────────────────────────────────────

    private static string MapV32VoucherType(string? value) => value?.ToUpperInvariant() switch
    {
        "INGRESO"  => "I",
        "EGRESO"   => "E",
        "TRASLADO" => "T",
        "NOMINA"   => "N",
        "PAGO"     => "P",
        _          => value ?? "I"
    };

    private static string MapV32PaymentScheme(string? value) => value switch
    {
        "02" => "PPD",
        _    => "PUE"
    };

    private static string MapV32TaxCode(string? value) => value?.ToUpperInvariant() switch
    {
        "IVA"  => "002",
        "IEPS" => "003",
        "ISR"  => "001",
        _      => value ?? "002"
    };

    // 3.2 stores tax rate as whole percentage (16), 3.3+ as decimal (0.160000)
    private static decimal? ParseV32TaxRate(string? value)
    {
        if (!decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var rate))
        {
            return null;
        }

        return rate > 1 ? rate / 100m : rate;
    }

    // ── Primitive helpers ─────────────────────────────────────────────────────

    private static DateTime ParseUtc(string value) =>
        DateTime.SpecifyKind(DateTime.Parse(value, CultureInfo.InvariantCulture), DateTimeKind.Utc);

    private static decimal ParseDecimal(string value) =>
        decimal.Parse(value, CultureInfo.InvariantCulture);

    private static decimal? ParseOptionalDecimal(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : decimal.Parse(value, CultureInfo.InvariantCulture);

    private static string Attr(XElement element, string name) =>
        element.Attribute(name)?.Value
        ?? throw new InvalidOperationException(
            $"Missing required attribute '{name}' on <{element.Name.LocalName}>.");
}
