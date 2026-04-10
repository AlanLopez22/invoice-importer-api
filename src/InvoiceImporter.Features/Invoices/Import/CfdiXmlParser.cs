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
            IssuedAt: DateTime.Parse(Attr(comprobante, "Fecha"), CultureInfo.InvariantCulture),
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
            StampedAt: DateTime.Parse(Attr(timbre, "FechaTimbrado"), CultureInfo.InvariantCulture));
    }

    private static string Attr(XElement element, string name) =>
        element.Attribute(name)?.Value
        ?? throw new InvalidOperationException(
            $"Missing required attribute '{name}' on <{element.Name.LocalName}>.");
}
