using FluentAssertions;
using InvoiceImporter.Features.Invoices.Import;

namespace InvoiceImporter.Tests.Invoices;

public class CfdiXmlParserTests
{
    // ─── Parse (import) ───────────────────────────────────────────────────────

    [Fact]
    public void Parse_WithValidXml_ShouldReturnCorrectData()
    {
        var xml = CfdiXmlBuilder.Build();

        var result = CfdiXmlParser.Parse(xml);

        result.FolioFiscal.Should().Be(Guid.Parse(CfdiXmlBuilder.ValidUuid));
        result.CfdiVersion.Should().Be("4.0");
        result.ReceiverTaxId.Should().Be("AASL851020DF2");
        result.ReceiverName.Should().Be("LUIS ENRIQUE ARAIZA SPILLER");
        result.ReceiverPostalCode.Should().Be("85170");
        result.ReceiverTaxRegime.Should().Be("621");
        result.CfdiUsage.Should().Be("G03");
        result.SubTotal.Should().Be(1400.00m);
        result.Total.Should().Be(1624.00m);
        result.Currency.Should().Be("MXN");
        result.VoucherTypeCode.Should().Be("I");
        result.PaymentSchemeCode.Should().Be("PUE");
        result.PaymentMethod.Should().Be("01");
        result.IssuePostalCode.Should().Be("85170");
        result.IssuedAt.Should().Be(new DateTime(2024, 5, 9, 7, 53, 4));
        result.StampedAt.Should().Be(new DateTime(2024, 5, 9, 7, 53, 51));
    }

    [Fact]
    public void Parse_WithMissingComprobante_ShouldThrow()
    {
        var xml = "<root/>"u8.ToArray();

        var act = () => CfdiXmlParser.Parse(xml);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Comprobante*");
    }

    [Fact]
    public void Parse_WithMissingReceptor_ShouldThrow()
    {
        var xml = System.Text.Encoding.UTF8.GetBytes("""
            <cfdi:Comprobante xmlns:cfdi="http://www.sat.gob.mx/cfd/4"
                Version="4.0" Fecha="2024-01-01T00:00:00" FormaPago="01"
                MetodoPago="PUE" SubTotal="100" Total="116" Moneda="MXN"
                TipoDeComprobante="I" LugarExpedicion="12345"
                NoCertificado="123" Sello="X" Exportacion="01">
              <cfdi:Emisor Rfc="X" Nombre="X" RegimenFiscal="601"/>
            </cfdi:Comprobante>
            """);

        var act = () => CfdiXmlParser.Parse(xml);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Receptor*");
    }

    [Fact]
    public void Parse_WithMissingTimbre_ShouldThrow()
    {
        var xml = CfdiXmlBuilder.Build(includeTimbre: false);

        var act = () => CfdiXmlParser.Parse(xml);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*TimbreFiscalDigital*");
    }

    [Fact]
    public void Parse_WithInvalidDecimal_ShouldThrow()
    {
        var xml = CfdiXmlBuilder.Build(subTotal: "NOT_A_NUMBER");

        var act = () => CfdiXmlParser.Parse(xml);

        act.Should().Throw<Exception>();
    }

    // ─── ParseForPdf ──────────────────────────────────────────────────────────

    [Fact]
    public void ParseForPdf_WithValidXml_ShouldReturnIssuerData()
    {
        var xml = CfdiXmlBuilder.Build();

        var result = CfdiXmlParser.ParseForPdf(xml);

        result.IssuerTaxId.Should().Be("LOMG561212R12");
        result.IssuerName.Should().Be("AFINACIONES DE OBREGON");
        result.IssuerTaxRegimeCode.Should().Be("621");
    }

    [Fact]
    public void ParseForPdf_WithValidXml_ShouldReturnLineItems()
    {
        var xml = CfdiXmlBuilder.Build();

        var result = CfdiXmlParser.ParseForPdf(xml);

        result.LineItems.Should().HaveCount(1);
        var item = result.LineItems[0];
        item.ProductServiceCode.Should().Be("78181500");
        item.Quantity.Should().Be(1m);
        item.UnitCode.Should().Be("E48");
        item.UnitValue.Should().Be(1400.00m);
        item.Amount.Should().Be(1400.00m);
        item.TaxObjectCode.Should().Be("02");
    }

    [Fact]
    public void ParseForPdf_WithValidXml_ShouldReturnItemTaxes()
    {
        var xml = CfdiXmlBuilder.Build();

        var result = CfdiXmlParser.ParseForPdf(xml);

        var taxes = result.LineItems[0].Taxes;
        taxes.Should().HaveCount(1);
        taxes[0].IsTransfer.Should().BeTrue();
        taxes[0].TaxCode.Should().Be("002");
        taxes[0].TaxFactor.Should().Be("Tasa");
        taxes[0].Rate.Should().Be(0.160000m);
        taxes[0].Amount.Should().Be(224.00m);
    }

    [Fact]
    public void ParseForPdf_WithValidXml_ShouldReturnSealData()
    {
        var xml = CfdiXmlBuilder.Build();

        var result = CfdiXmlParser.ParseForPdf(xml);

        result.CfdiSeal.Should().Be("CFDI_SEAL_VALUE");
        result.SatSeal.Should().Be("SAT_SEAL_VALUE");
        result.CfdiSealInTimbre.Should().Be("CFDI_SEAL_VALUE");
        result.CertifierTaxId.Should().Be("SAT970701NN3");
        result.CertifierCertNo.Should().Be("00001000000504465028");
    }

    [Fact]
    public void ParseForPdf_WithNoConceptos_ShouldReturnEmptyLineItems()
    {
        var xml = CfdiXmlBuilder.Build(includeConcepto: false);

        var result = CfdiXmlParser.ParseForPdf(xml);

        result.LineItems.Should().BeEmpty();
    }
}
