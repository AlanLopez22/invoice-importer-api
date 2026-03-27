namespace InvoiceImporter.Storage;

public static class ServiceCollectionExtension
{
    public static IServiceCollection ConfigureStorage(this IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection storageSection = configuration.GetSection("Storage");
        IEnumerable<IConfigurationSection> children = storageSection.GetChildren();

        if (!children.Any())
        {
            throw new SettingsException("No Storage configuration found.");
        }

        services.ConfigureAndValidate<StorageSettings>(storageSection);

        services.AddSingleton<IMinioClient>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<StorageSettings>>().Value;

            return new MinioClient()
                .WithEndpoint(settings.Endpoint)
                .WithCredentials(settings.AccessKey, settings.SecretKey)
                .WithSSL(settings.UseSSL)
                .Build();
        });

        services.AddScoped<IStorageService, StorageService>();

        return services;
    }
}
