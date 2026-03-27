namespace InvoiceImporter.Api.Localizers;

internal sealed class LocalizationMiddleware : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var cultureKey = context.Request.Headers.AcceptLanguage.ToString();

        if (string.IsNullOrEmpty(cultureKey))
        {
            cultureKey = "es-MX";
        }

        if (DoesCultureExist(cultureKey))
        {
            var culture = new CultureInfo(cultureKey);
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
        }

        await next(context);
    }
    private static bool DoesCultureExist(string cultureName)
    {
        return CultureInfo
            .GetCultures(CultureTypes.AllCultures)
            .Any(culture => string.Equals(culture.Name, cultureName, StringComparison.OrdinalIgnoreCase));
    }
}
