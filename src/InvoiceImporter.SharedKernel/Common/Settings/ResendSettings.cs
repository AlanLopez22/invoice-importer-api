namespace InvoiceImporter.SharedKernel.Common.Settings;

public class ResendSettings : ISettings
{
    private static readonly EmailAddressAttribute _emailAddress = new();

    public string ApiKey { get; set; } = string.Empty;

    public string FromEmail { get; set; } = string.Empty;

    public string FromDisplay { get; set; } = string.Empty;

    public void Validate()
    {
        List<string> errors = [];
        Dictionary<string, string> requiredProps = new()
        {
            { nameof(ApiKey), ApiKey },
            { nameof(FromEmail), FromEmail },
        };

        foreach (KeyValuePair<string, string> item in requiredProps)
        {
            if (string.IsNullOrEmpty(item.Value))
            {
                errors.Add($"{item.Key} is required.");
            }
        }

        if (!string.IsNullOrEmpty(FromEmail) && !_emailAddress.IsValid(FromEmail))
        {
            errors.Add($"{nameof(FromEmail)} address {FromEmail} is not a valid email address.");
        }

        if (errors.Count != 0)
        {
            throw new SettingsException(string.Join(Environment.NewLine, errors));
        }
    }
}
