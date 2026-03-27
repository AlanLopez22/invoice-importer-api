namespace InvoiceImporter.SharedKernel.Common.Settings;

public record AuthSettings : ISettings
{
    public AuthSettings() { }

    public AuthSettings(string authorityEndpoint, string audience)
    {
        AuthorityEndpoint = authorityEndpoint;
        Audience = audience;
    }

    public string AuthorityEndpoint { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    public void Validate()
    {
        List<string> errors = [];
        Dictionary<string, string> requiredProps = new()
        {
            { nameof(AuthorityEndpoint), AuthorityEndpoint },
            { nameof(Audience), Audience },
        };

        foreach (KeyValuePair<string, string> item in requiredProps)
        {
            if (string.IsNullOrEmpty(item.Value))
            {
                errors.Add($"{item.Key} is required.");
            }
        }

        if (errors.Count != 0)
        {
            throw new SettingsException(string.Join(Environment.NewLine, errors));
        }
    }
}
