namespace InvoiceImporter.Api.Localizers;

internal sealed class JsonStringLocalizerFactory(IDistributedCache cache) : IStringLocalizerFactory
{
    private readonly IDistributedCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));

    public IStringLocalizer Create(Type resourceSource) => Create();
    public IStringLocalizer Create(string baseName, string location) => Create();

    private JsonStringLocalizer Create()
    {
        // Create an instance of JsonStringLocalizer and load the data
        var localizer = new JsonStringLocalizer(_cache);
        localizer.LoadLocalizationDataAsync().GetAwaiter().GetResult();  // Ensure data is loaded synchronously for the first request

        return localizer;
    }
}
