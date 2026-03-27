namespace InvoiceImporter.SharedKernel;
public static class ApplicationConstants
{
    public const string BearerPolicy = "Bearer";
    public const string InvoiceImporterConnection = "InvoiceImporterConnection";
    public const string DefaultPolicy = "default";
    public const string DecimalColumnType = "decimal(10, 2)";
    public const string AssetsFolder = "Assets";

    public const int ShortStringValueLength = 50;
    public const int StandardStringValueLength = 100;
    public const int LongStringValueLength = 1000;

    public const string AlphaNumericRegex = @"^[\w\-\s\.]+$";
    public const string CurrencyRegex = @"^[0-9]+(\.[0-9]{1,2})?$";
    public const string OnlyLettersRegex = @"^[a-zA-Z\u00C0-\u00D6\u00D8-\u00f6\u00f8-\u00ff\s\.]+$";
    public const string OnlyNumbersRegex = @"^[0-9]*$";
    public const string PhonePattern = @"^\(?([0-9]{3})\)?[-. ]?([0-9]{3})[-. ]?([0-9]{4})$";
    public const string WebSiteRegex = @"^(http:\/\/www\.|https:\/\/www\.|http:\/\/|https:\/\/)?[a-z0-9]+([\-\.]{1}[a-z0-9]+)*\.[a-z]{2,5}(:[0-9]{1,5})?(\/.*)?$";
}
