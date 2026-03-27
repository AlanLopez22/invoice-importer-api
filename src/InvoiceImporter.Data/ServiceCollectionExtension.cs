namespace InvoiceImporter.Data;

public static class ServiceCollectionExtension
{
    public static IServiceCollection ConfigurePersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        var connectionString = configuration.GetConnectionString(ApplicationConstants.InvoiceImporterConnection);

        services
            .AddScoped<ApplicationSeedDataService>()
            .AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>()
            .AddScoped<ISaveChangesInterceptor, AuditLogEntityInterceptor>()
            .AddScoped<ISaveChangesInterceptor, DispatchDomainEventsInterceptor>()
            .AddDbContext<ApplicationDbContext>((sp, options) =>
            {
                options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
                options.UseNpgsql(connectionString);
            });

        services.AddHealthChecks()
            .AddNpgSql(connectionString!, name: "postgresql", tags: ["db", "ready"]);

        return services;
    }
}
