using FluentAssertions;
using InvoiceImporter.Features.Invoices;

namespace InvoiceImporter.Tests.Invoices;

public class SpanishAmountWordsTests
{
    [Theory]
    [InlineData(0.00, "CERO 00/100 M.N.")]
    [InlineData(1.00, "UN 00/100 M.N.")]
    [InlineData(10.00, "DIEZ 00/100 M.N.")]
    [InlineData(11.00, "ONCE 00/100 M.N.")]
    [InlineData(15.00, "QUINCE 00/100 M.N.")]
    [InlineData(20.00, "VEINTE 00/100 M.N.")]
    [InlineData(21.00, "VEINTIÚN 00/100 M.N.")]
    [InlineData(30.00, "TREINTA 00/100 M.N.")]
    [InlineData(31.00, "TREINTA Y UN 00/100 M.N.")]
    [InlineData(100.00, "CIEN 00/100 M.N.")]
    [InlineData(101.00, "CIENTO UN 00/100 M.N.")]
    [InlineData(500.00, "QUINIENTOS 00/100 M.N.")]
    [InlineData(999.00, "NOVECIENTOS NOVENTA Y NUEVE 00/100 M.N.")]
    [InlineData(1000.00, "UN MIL 00/100 M.N.")]
    [InlineData(1400.00, "UN MIL CUATROCIENTOS 00/100 M.N.")]
    [InlineData(1624.00, "UN MIL SEISCIENTOS VEINTICUATRO 00/100 M.N.")]
    [InlineData(2000.00, "DOS MIL 00/100 M.N.")]
    [InlineData(10000.00, "DIEZ MIL 00/100 M.N.")]
    [InlineData(1000000.00, "UN MILLÓN 00/100 M.N.")]
    [InlineData(2000000.00, "DOS MILLONES 00/100 M.N.")]
    public void Convert_ShouldReturnCorrectWords(decimal amount, string expected)
    {
        SpanishAmountWords.Convert(amount).Should().Be(expected);
    }

    [Theory]
    [InlineData(10.50, "50")]
    [InlineData(99.99, "99")]
    [InlineData(1.01, "01")]
    public void Convert_ShouldFormatCentsWithTwoDigits(decimal amount, string expectedCents)
    {
        var result = SpanishAmountWords.Convert(amount);
        result.Should().Contain($"{expectedCents}/100 M.N.");
    }

    [Fact]
    public void Convert_ShouldAlwaysEndWithMN()
    {
        SpanishAmountWords.Convert(12345.67m).Should().EndWith("M.N.");
    }

    [Fact]
    public void Convert_ShouldReturnUpperCase()
    {
        var result = SpanishAmountWords.Convert(1624.00m);
        result.Should().Be(result.ToUpperInvariant());
    }
}
