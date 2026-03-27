using InvoiceImporter.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, _, configuration) =>
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext());

var app = builder
        .ConfigureServices()
        .ConfigurePipeline();

await app.RunAsync();
