namespace InvoiceImporter.Notification;
public static class ServiceCollectionExtension
{
    public static IServiceCollection ConfigurationNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection smtpSection = configuration.GetSection("SMTP");
        IEnumerable<IConfigurationSection> children = smtpSection.GetChildren();

        if (!children.Any())
        {
            throw new SettingsException("No SMTP configuration found.");
        }

        return services.ConfigureAndValidate<SmtpSettings>(smtpSection)
            .AddTransient<IEmailSender, EmailSender>();
    }
}
