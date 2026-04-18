namespace InvoiceImporter.Api.Extensions;

internal static class ObjectExtensions
{
    public static object? GetPropertyValue<T>(this T sourceObject, string propertyName)
    {
        if (sourceObject == null)
        {
            return null;
        }

        if (sourceObject.GetType().GetProperty(propertyName) == null)
        {
            return null;
        }

        return sourceObject.GetType().GetProperty(propertyName)?.GetValue(sourceObject, null);
    }
}