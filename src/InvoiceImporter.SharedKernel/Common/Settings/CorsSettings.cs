namespace InvoiceImporter.SharedKernel.Common.Settings;

[SuppressMessage("Performance", "CA1819:PropertiesShouldNotReturnArrays", Justification = "Settings DTO bound from configuration.")]
public record CorsSettings : ISettings
{
    public CorsSettings() { }

    public CorsSettings(string[] allowedOrigins)
    {
        AllowedOrigins = allowedOrigins;
    }

    public string[] AllowedOrigins { get; init; } = [];

    public void Validate()
    {
        if (AllowedOrigins is null || AllowedOrigins.Length == 0)
        {
            throw new SettingsException($"{nameof(AllowedOrigins)} must contain at least one origin.");
        }
    }
}
