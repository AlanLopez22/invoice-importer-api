using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using InvoiceImporter.Api.Middleware;
using InvoiceImporter.Features.Invoices;
using InvoiceImporter.Storage;
using QuestPDF.Infrastructure;

namespace InvoiceImporter.Api;

internal static class HostingExtensions
{
    public static WebApplication ConfigureServices(this WebApplicationBuilder builder)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        builder.Services.ConfigureLocalization();
        builder.Services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
            options.ApiVersionReader = ApiVersionReader.Combine(
                new QueryStringApiVersionReader("api-version"), // Read version from query string
                new HeaderApiVersionReader("x-api-version"), // Read version from header
                new UrlSegmentApiVersionReader() // Read version from URL segment
            );
        });
        builder.Services.ConfigureProblemDetails();
        builder.Services.AddOpenApi();
        builder.Services.AddHttpContextAccessor();
        builder.Services.ConfigureCurrentUser();
        builder.Services.AddResponseCompression(options => options.EnableForHttps = true);

        builder.Services.ConfigureCors(builder.Configuration);
        builder.Services.ConfigureRouting();
        builder.Services.ConfigurePersistence(builder.Configuration);
        builder.Services.ConfigureApplication(typeof(Program).Assembly, typeof(IEndpointDefinition).Assembly);
        builder.Services.Configure<PdfBrandingSettings>(
            builder.Configuration.GetSection(PdfBrandingSettings.SectionName));
        builder.Services.ConfigurationNotifications(builder.Configuration);
        builder.Services.ConfigureStorage(builder.Configuration);
        builder.Services.ConfigureAuthentication(builder.Configuration);
        builder.Services.ConfigureAuthorization();
        builder.Services.ConfigureRateLimiting(builder.Configuration);
        builder.Services.ConfigureObservability(builder.Configuration);

        return builder.Build();
    }
    public static WebApplication ConfigurePipeline(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.MapPrometheusScrapingEndpoint("/metrics");
        app.MapHealthChecks("/healthcheck", new HealthCheckOptions
        {
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json";

                var response = new
                {
                    status = report.Status.ToString(),
                    duration = report.TotalDuration.TotalMilliseconds,
                    entries = report.Entries.Select(e => new
                    {
                        name = e.Key,
                        status = e.Value.Status.ToString(),
                        duration = e.Value.Duration.TotalMilliseconds,
                        description = e.Value.Description,
                    }),
                };

                await context.Response.WriteAsJsonAsync(response);
            },
        });
        app.UseSerilogRequestLogging();
        app.UseLocalization();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi()
                .CacheOutput();
            app.MapScalarApiReference();
            app.MapGet("/", () => Results.Redirect("/scalar/v1", permanent: false));
        }
        else
        {
            app.UseHsts();
            app.UseSecurityHeaders();

            app.UseForwardedHeaders(new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            });
        }

        app.UseHttpsRedirection();
        app.UseResponseCompression();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseCors(ApplicationConstants.DefaultPolicy);
        app.UseRateLimiter();

        app.UseAuthentication();
        app.UseAuthorization();

        app.RegisterEndpoints(typeof(IEndpointDefinition).Assembly);

        return app;
    }

    private static void ConfigureProblemDetails(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            context.ProblemDetails.Instance =
                $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";

            context.ProblemDetails.Extensions.TryAdd("requestId", context.HttpContext.TraceIdentifier);

            var activity = context.HttpContext.Features.Get<IHttpActivityFeature>()?.Activity;
            context.ProblemDetails.Extensions.TryAdd("traceId", activity?.Id);
        });
        services.AddOptions();
        services.Add(ServiceDescriptor.Singleton<IExceptionHandler>(sp =>
            new ExceptionHandler(
                sp.GetRequiredService<IProblemDetailsService>(),
                sp.GetRequiredService<IStringLocalizerFactory>().Create(typeof(ExceptionHandler)))));
    }
    private static void ConfigureCors(this IServiceCollection services, ConfigurationManager configuration)
    {
        var corsSection = configuration.GetSection("Cors");
        services.ConfigureAndValidate<CorsSettings>(corsSection);
        var corsSettings = corsSection.Get<CorsSettings>();

        services.AddCors(options =>
        {
            options.DefaultPolicyName = ApplicationConstants.DefaultPolicy;
            options.AddPolicy(ApplicationConstants.DefaultPolicy, builder => builder.AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()
                    .WithExposedHeaders(HeaderNames.ContentDisposition)
                    .WithOrigins(corsSettings!.AllowedOrigins));
        });
    }
    private static void ConfigureRateLimiting(this IServiceCollection services, ConfigurationManager configuration)
    {
        var rateLimitingSection = configuration.GetSection("RateLimiting");
        services.ConfigureAndValidate<RateLimitingSettings>(rateLimitingSection);
        var settings = rateLimitingSection.Get<RateLimitingSettings>()!;

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter("fixed", limiterOptions =>
            {
                limiterOptions.PermitLimit = settings.PermitLimit;
                limiterOptions.Window = TimeSpan.FromSeconds(settings.WindowInSeconds);
                limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                limiterOptions.QueueLimit = 0;
            });
        });
    }
    private static void ConfigureRouting(this IServiceCollection services)
    {
        services.Configure<RouteOptions>(options => options.LowercaseUrls = true);
        services.AddValidatorsFromAssemblies(
            [typeof(ValidationErrorResult).Assembly, typeof(IEndpointDefinition).Assembly],
            ServiceLifetime.Transient);
    }
    private static void ConfigureCurrentUser(this IServiceCollection services)
    {
        services.AddScoped<IUserIdentity>(sp =>
            new UserIdentity(
                sp.GetRequiredService<IHttpContextAccessor>(),
                sp.GetRequiredService<IStringLocalizer<UserIdentity>>()));
    }
    private static void ConfigureLocalization(this IServiceCollection services)
    {
        services.AddLocalization(opt => opt.ResourcesPath = ApplicationConstants.AssetsFolder);
        services.AddSingleton(new LocalizationMiddleware());
        services.AddDistributedMemoryCache();
        services.AddSingleton<IStringLocalizerFactory>(sp =>
            new JsonStringLocalizerFactory(sp.GetRequiredService<IDistributedCache>()));
    }
    private static void ConfigureAuthentication(this IServiceCollection services, ConfigurationManager configuration)
    {
        var authenticationSection = configuration.GetSection("Authentication");
        var children = authenticationSection.GetChildren();

        if (!children.Any())
        {
            throw new SettingsException("No Authentication configuration found.");
        }

        services.ConfigureAndValidate<AuthSettings>(authenticationSection);
        var authSettings = authenticationSection.Get<AuthSettings>() ?? throw new SettingsException("Authentication settings are invalid.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Auth0 domain — e.g. https://YOUR_TENANT.auth0.com/
                options.Authority = authSettings.AuthorityEndpoint;
                // API Identifier from the Auth0 dashboard
                options.Audience = authSettings.Audience;
                // Auth0 always serves over HTTPS; disable only for local testing
                options.RequireHttpsMetadata = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    NameClaimType = "name",
                    // TODO: If using Auth0 RBAC, add a custom claim in an Auth0 Action
                    // and set this to your namespace, e.g. "https://YOUR_NAMESPACE/roles"
                    RoleClaimType = "role",
                };
            });
    }
    private static void ConfigureAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(ApplicationConstants.DefaultPolicy, builder => builder.RequireAuthenticatedUser());
            options.DefaultPolicy = options.GetPolicy(ApplicationConstants.DefaultPolicy)!;
        });
    }
    private static void UseLocalization(this IApplicationBuilder app)
    {
        var supportedCultures = new[] { "en-US", "es-MX" };
        var options = new RequestLocalizationOptions()
        .SetDefaultCulture(supportedCultures[1])
        .AddSupportedCultures(supportedCultures)
        .AddSupportedUICultures(supportedCultures);

        app.UseRequestLocalization(options);
        app.UseMiddleware<LocalizationMiddleware>();
    }
}
