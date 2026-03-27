namespace InvoiceImporter.SharedKernel.Extensions;

public static class EnabledStatusExtensions
{
    public static string ToLocalizationKey(this EnabledStatus status)
    {
        return status switch
        {
            EnabledStatus.Deleted => LocalizationKeys.DeletedKey,
            EnabledStatus.Disabled => LocalizationKeys.DisabledKey,
            _ => LocalizationKeys.EnabledKey
        };
    }
}
