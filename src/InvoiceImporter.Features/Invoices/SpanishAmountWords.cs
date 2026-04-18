using System.Text;

namespace InvoiceImporter.Features.Invoices;

internal static class SpanishAmountWords
{
    private static readonly string[] Units =
    [
        "", "UN", "DOS", "TRES", "CUATRO", "CINCO", "SEIS", "SIETE", "OCHO", "NUEVE",
        "DIEZ", "ONCE", "DOCE", "TRECE", "CATORCE", "QUINCE",
        "DIECISÉIS", "DIECISIETE", "DIECIOCHO", "DIECINUEVE",
        "VEINTE", "VEINTIÚN", "VEINTIDÓS", "VEINTITRÉS", "VEINTICUATRO",
        "VEINTICINCO", "VEINTISÉIS", "VEINTISIETE", "VEINTIOCHO", "VEINTINUEVE"
    ];

    private static readonly string[] Tens =
        ["", "", "VEINTE", "TREINTA", "CUARENTA", "CINCUENTA", "SESENTA", "SETENTA", "OCHENTA", "NOVENTA"];

    private static readonly string[] Hundreds =
    [
        "", "CIENTO", "DOSCIENTOS", "TRESCIENTOS", "CUATROCIENTOS", "QUINIENTOS",
        "SEISCIENTOS", "SETECIENTOS", "OCHOCIENTOS", "NOVECIENTOS"
    ];

    /// <summary>
    /// Converts a decimal monetary amount to Spanish uppercase words.
    /// e.g. 1624.00 → "UN MIL SEISCIENTOS VEINTICUATRO 00/100 M.N."
    /// </summary>
    public static string Convert(decimal amount)
    {
        var intPart = (long)Math.Truncate(amount);
        var cents = (int)Math.Round((amount - Math.Truncate(amount)) * 100);
        return $"{ConvertInteger(intPart)} {cents:D2}/100 M.N.";
    }

    private static string ConvertInteger(long n)
    {
        if (n == 0)
        {
            return "CERO";
        }
        if (n < 0)
        {
            return "MENOS " + ConvertInteger(-n);
        }
        if (n < 30)
        {
            return Units[n];
        }

        if (n < 100)
        {
            var ten = (int)(n / 10);
            var unit = (int)(n % 10);
            return unit == 0 ? Tens[ten] : $"{Tens[ten]} Y {Units[unit]}";
        }

        if (n == 100)
        {
            return "CIEN";
        }

        if (n < 1_000)
        {
            var hundred = (int)(n / 100);
            var rem = (int)(n % 100);
            return rem == 0 ? Hundreds[hundred] : $"{Hundreds[hundred]} {ConvertInteger(rem)}";
        }

        if (n < 2_000)
        {
            var rem = n - 1_000;
            return rem == 0 ? "UN MIL" : $"UN MIL {ConvertInteger(rem)}";
        }

        if (n < 1_000_000)
        {
            var thousands = n / 1_000;
            var rem = n % 1_000;
            var thousandStr = ConvertInteger(thousands) + " MIL";
            return rem == 0 ? thousandStr : $"{thousandStr} {ConvertInteger(rem)}";
        }

        if (n < 1_000_000_000)
        {
            var millions = n / 1_000_000;
            var rem = n % 1_000_000;
            var millionStr = millions == 1 ? "UN MILLÓN" : $"{ConvertInteger(millions)} MILLONES";
            return rem == 0 ? millionStr : $"{millionStr} {ConvertInteger(rem)}";
        }

        // Billions (unlikely for invoice amounts but included for completeness)
        var billions = n / 1_000_000_000;
        var billionRem = n % 1_000_000_000;
        var billionStr = billions == 1 ? "UN MIL MILLONES" : $"{ConvertInteger(billions)} MIL MILLONES";
        return billionRem == 0 ? billionStr : $"{billionStr} {ConvertInteger(billionRem)}";
    }
}