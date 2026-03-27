namespace InvoiceImporter.Api.Filters;

internal sealed class ExceptionHandler(IProblemDetailsService problemDetailsService, IStringLocalizer localizer) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            var validationProblemDetails = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Type = nameof(ValidationException)
            };

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                Exception = exception,
                HttpContext = httpContext,
                ProblemDetails = validationProblemDetails
            });
        }

        var title = localizer[LocalizationKeys.UnhandledExceptionKey];
        var problemDetails = new ProblemDetails
        {
            Status = exception switch
            {
                ArgumentException
                or ArgumentNullException
                or ArgumentOutOfRangeException
                or SettingsException
                    => StatusCodes.Status400BadRequest,
                Exception
                or _
                    => StatusCodes.Status500InternalServerError
            },
            Title = title,
            Type = exception.GetType().Name,
        };

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            Exception = exception,
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
    }
}
