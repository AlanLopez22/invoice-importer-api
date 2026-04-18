namespace InvoiceImporter.SharedKernel.Extensions;

public static class ConfigurationExtensions
{
    public static IServiceCollection ConfigureAndValidate<TOptions>(this IServiceCollection services, IConfiguration config)
        where TOptions : class, ISettings
    {
        return services.ConfigureAndValidate<TOptions>(Options.DefaultName, config);
    }

    public static IServiceCollection ConfigureAndValidate<TOptions>(this IServiceCollection services, string name, IConfiguration config)
        where TOptions : class, ISettings
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(config);

        services
            .AddOptions<TOptions>(name)
            .Bind(config)
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<TOptions>>(new SettingsValidateOptions<TOptions>(name));

        return services;
    }

    private sealed class SettingsValidateOptions<TOptions>(string name) : IValidateOptions<TOptions>
        where TOptions : class, ISettings
    {
        public ValidateOptionsResult Validate(string? optionsName, TOptions options)
        {
            if (optionsName != null && optionsName != name)
            {
                return ValidateOptionsResult.Skip;
            }

            try
            {
                options.Validate();
                return ValidateOptionsResult.Success;
            }
            catch (SettingsException ex)
            {
                return ValidateOptionsResult.Fail(ex.Message);
            }
        }
    }
}