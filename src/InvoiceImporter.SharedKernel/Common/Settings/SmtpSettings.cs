namespace InvoiceImporter.SharedKernel.Common.Settings;

public class SmtpSettings : ISettings
{
    private static readonly EmailAddressAttribute _emailAddres = new();

    public string Host { get; set; } = string.Empty;

    public string User { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FromEmail { get; set; } = string.Empty;

    public string FromDisplay { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public bool EnableSsl { get; set; } = true;

    public int? Timeout { get; set; }

    public void Validate()
    {
        List<string> errors = [];
        Dictionary<string, string> requiredProps = new()
        {
            { nameof(Host), Host },
            { nameof(User), User },
            { nameof(Password), Password },
            { nameof(FromEmail), FromEmail },
        };

        foreach (KeyValuePair<string, string> item in requiredProps)
        {
            if (string.IsNullOrEmpty(item.Value))
            {
                errors.Add($"{item.Key} is required.");
            }
        }

        if (string.IsNullOrEmpty(FromEmail) && _emailAddres.IsValid(FromEmail))
        {
            errors.Add($"{nameof(FromEmail)} address {FromEmail} is not a valid email address.");
        }

        if (Timeout.HasValue && Timeout.Value <= 0)
        {
            errors.Add($"{nameof(Timeout)} value {Timeout} is out of range.");
        }

        if (errors.Count != 0)
        {
            throw new SettingsException(string.Join(Environment.NewLine, errors));
        }
    }
}
