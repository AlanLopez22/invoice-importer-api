namespace InvoiceImporter.Notification;
public static class ServiceCollectionExtension
{
    private const string ResendBaseAddress = "https://api.resend.com/";

    public static IServiceCollection ConfigurationNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection resendSection = configuration.GetSection("Resend");
        IEnumerable<IConfigurationSection> children = resendSection.GetChildren();

        if (!children.Any())
        {
            throw new SettingsException("No Resend configuration found.");
        }

        services.ConfigureAndValidate<ResendSettings>(resendSection);

        services.AddHttpClient<IEmailSender, EmailSender>((sp, client) =>
        {
            var settings = sp.GetRequiredService<IOptions<ResendSettings>>().Value;
            client.BaseAddress = new Uri(ResendBaseAddress);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        });

        return services;
    }
}
