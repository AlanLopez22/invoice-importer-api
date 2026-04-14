using FluentAssertions;
using InvoiceImporter.Features.Invoices;

namespace InvoiceImporter.Tests.Invoices;

public class CfdiCatalogsTests
{
    [Theory]
    [InlineData("I", "Ingreso")]
    [InlineData("E", "Egreso")]
    [InlineData("T", "Traslado")]
    [InlineData("N", "Nómina")]
    [InlineData("P", "Pago")]
    public void VoucherTypeName_ShouldReturnKnownName(string code, string expected)
    {
        CfdiCatalogs.VoucherTypeName(code).Should().Be(expected);
    }

    [Fact]
    public void VoucherTypeName_UnknownCode_ShouldReturnCode()
    {
        CfdiCatalogs.VoucherTypeName("Z").Should().Be("Z");
    }

    [Theory]
    [InlineData("PUE", "Pago en una sola exhibición")]
    [InlineData("PPD", "Pago en parcialidades o diferido")]
    public void PaymentSchemeName_ShouldReturnKnownName(string code, string expected)
    {
        CfdiCatalogs.PaymentSchemeName(code).Should().Be(expected);
    }

    [Theory]
    [InlineData("01", "Efectivo")]
    [InlineData("03", "Transferencia electrónica de fondos")]
    [InlineData("04", "Tarjeta de crédito")]
    [InlineData("28", "Tarjeta de débito")]
    [InlineData("99", "Por definir")]
    public void PaymentMethodName_ShouldReturnKnownName(string code, string expected)
    {
        CfdiCatalogs.PaymentMethodName(code).Should().Be(expected);
    }

    [Theory]
    [InlineData("601", "General de Ley Personas Morales")]
    [InlineData("612", "Personas Físicas con Actividades Empresariales y Profesionales")]
    [InlineData("621", "Incorporación Fiscal")]
    [InlineData("626", "Régimen Simplificado de Confianza")]
    public void TaxRegimeName_ShouldReturnKnownName(string code, string expected)
    {
        CfdiCatalogs.TaxRegimeName(code).Should().Be(expected);
    }

    [Theory]
    [InlineData("G01", "Adquisición de mercancias")]
    [InlineData("G03", "Gastos en general")]
    [InlineData("S01", "Sin efectos fiscales")]
    [InlineData("CP01", "Pagos")]
    public void CfdiUsageName_ShouldReturnKnownName(string code, string expected)
    {
        CfdiCatalogs.CfdiUsageName(code).Should().Be(expected);
    }

    [Theory]
    [InlineData("001", "ISR")]
    [InlineData("002", "IVA")]
    [InlineData("003", "IEPS")]
    public void TaxName_ShouldReturnKnownName(string code, string expected)
    {
        CfdiCatalogs.TaxName(code).Should().Be(expected);
    }

    [Theory]
    [InlineData("MXN", "Peso mexicano")]
    [InlineData("USD", "Dólar americano")]
    [InlineData("EUR", "Euro")]
    public void CurrencyName_ShouldReturnKnownName(string code, string expected)
    {
        CfdiCatalogs.CurrencyName(code).Should().Be(expected);
    }

    [Theory]
    [InlineData("01", "No aplica")]
    [InlineData("02", "Definitiva")]
    public void ExportName_ShouldReturnKnownName(string code, string expected)
    {
        CfdiCatalogs.ExportName(code).Should().Be(expected);
    }
}
