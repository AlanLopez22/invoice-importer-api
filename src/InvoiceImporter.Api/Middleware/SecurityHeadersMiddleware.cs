namespace InvoiceImporter.Api.Middleware;

internal static class SecurityHeadersMiddleware
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        return app.Use((context, next) =>
        {
            var headers = context.Response.Headers;

            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["X-Permitted-Cross-Domain-Policies"] = "none";
            headers["Permissions-Policy"] = "accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), usb=()";

            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            // Content-Security-Policy: restrict to self only (APIs typically don't serve HTML,
            // but this protects against accidental HTML responses)
            headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";

            return next(context);
        });
    }
}
