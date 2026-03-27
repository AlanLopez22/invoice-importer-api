namespace InvoiceImporter.SharedKernel.Common.Settings;

public record RateLimitingSettings : ISettings
{
    public RateLimitingSettings() { }

    public RateLimitingSettings(int permitLimit, int windowInSeconds)
    {
        PermitLimit = permitLimit;
        WindowInSeconds = windowInSeconds;
    }

    public int PermitLimit { get; init; }

    public int WindowInSeconds { get; init; }

    public void Validate()
    {
        List<string> errors = [];

        if (PermitLimit <= 0)
        {
            errors.Add($"{nameof(PermitLimit)} must be greater than zero.");
        }

        if (WindowInSeconds <= 0)
        {
            errors.Add($"{nameof(WindowInSeconds)} must be greater than zero.");
        }

        if (errors.Count != 0)
        {
            throw new SettingsException(string.Join(Environment.NewLine, errors));
        }
    }
}
