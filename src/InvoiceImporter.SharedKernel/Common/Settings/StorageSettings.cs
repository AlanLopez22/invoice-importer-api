namespace InvoiceImporter.SharedKernel.Common.Settings;

public class StorageSettings : ISettings
{
    public string Endpoint { get; set; } = string.Empty;

    public string AccessKey { get; set; } = string.Empty;

    public string SecretKey { get; set; } = string.Empty;

    public string BucketName { get; set; } = string.Empty;

    public bool UseSSL { get; set; } = true;

    public void Validate()
    {
        List<string> errors = [];
        Dictionary<string, string> requiredProps = new()
        {
            { nameof(Endpoint), Endpoint },
            { nameof(AccessKey), AccessKey },
            { nameof(SecretKey), SecretKey },
            { nameof(BucketName), BucketName },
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
