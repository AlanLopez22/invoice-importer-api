namespace InvoiceImporter.Data;

public sealed class ApplicationSeedDataService(ApplicationDbContext context, ILogger<ApplicationSeedDataService> logger)
{
    private readonly ApplicationDbContext _applicationDataContext = context;
    private readonly ILogger<ApplicationSeedDataService> _logger = logger;

    public async Task Run()
    {
        LogInformation("Migrate database");
        await _applicationDataContext.Database.MigrateAsync().ConfigureAwait(false);
    }

    [SuppressMessage("Performance", "CA1848:UseLogMessageDefine", Justification = "LoggerMessage.Define is disproportionate for a one-time seed-data helper.")]
    private void LogInformation(string message)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("{Message}", message);
        }
    }
}
