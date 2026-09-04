namespace InvoiceImporter.Api.Localizers;

internal sealed class JsonStringLocalizer(IDistributedCache cache) : IStringLocalizer
{
    private const string DefaultCulture = "es-MX";

    private readonly string _resourcePath = ApplicationConstants.AssetsFolder;
    private readonly string _culture = string.IsNullOrEmpty(Thread.CurrentThread.CurrentCulture.Name)
        ? DefaultCulture
        : Thread.CurrentThread.CurrentCulture.Name;
    private readonly IDistributedCache _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    private readonly DistributedCacheEntryOptions _cacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1)
    };
    private Dictionary<string, string> _localizedStrings = [];

    public LocalizedString this[string name]
    {
        get
        {
            var resourceFound = _localizedStrings.TryGetValue(name, out string? value);
            return new LocalizedString(name, value ?? name, resourceFound);
        }
    }

    public LocalizedString this[string name, params object[] arguments]
    {
        get
        {
            var actualValue = this[name];
            return !actualValue.ResourceNotFound
                ? new LocalizedString(name, string.Format(CultureInfo.CurrentCulture, actualValue.Value, arguments), false)
                : actualValue;
        }
    }
    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
    {
        return _localizedStrings.Select(kv => new LocalizedString(kv.Key, kv.Value, resourceNotFound: false));
    }

    public async Task LoadLocalizationDataAsync(CancellationToken cancellationToken = default)
    {
        // Check the cache first
        var cacheKey = $"localization_{_culture}";

        var cachedData = await _cache.GetStringAsync(cacheKey, cancellationToken);

        if (cachedData != null)
        {
            // If cache exists, deserialize the cached data
            _localizedStrings = JsonSerializer.Deserialize<Dictionary<string, string>>(cachedData) ?? [];
            return;
        }

        await GetAndSetFromCache(cacheKey, cancellationToken);
    }

    private async Task GetAndSetFromCache(string cacheKey, CancellationToken cancellationToken = default)
    {
        await SetLocalizationFromFile(cancellationToken);

        // Store the data in the cache for future requests
        string serializedData = await SerializeLocalization(cancellationToken);

        await _cache.SetStringAsync(cacheKey, serializedData, _cacheOptions, cancellationToken);
    }

    private async Task SetLocalizationFromFile( CancellationToken cancellationToken = default)
    {
        var filePath = GetLanguageFile();

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Localization file for culture '{_culture}', {filePath}");
        }

        var jsonContent = await File.ReadAllTextAsync(filePath, cancellationToken);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(jsonContent));
        _localizedStrings = await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(stream, cancellationToken: cancellationToken) ?? [];
    }

    private async Task<string> SerializeLocalization(CancellationToken cancellationToken = default)
    {
        using var memoryStream = new MemoryStream();
        await JsonSerializer.SerializeAsync(memoryStream, _localizedStrings, cancellationToken: cancellationToken);
        memoryStream.Position = 0;
        using var reader = new StreamReader(memoryStream);
        return await reader.ReadToEndAsync(cancellationToken);
    }

    private string GetLanguageFile()
    {
        return Path.Combine($"{Directory.GetCurrentDirectory()}/{_resourcePath}/{_culture}.json");
    }
}
