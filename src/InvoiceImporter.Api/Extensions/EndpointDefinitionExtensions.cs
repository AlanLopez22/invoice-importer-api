using System.Reflection;

namespace InvoiceImporter.Api.Extensions;

internal static class EndpointDefinitionExtensions
{
    public static IEndpointRouteBuilder RegisterEndpoints(this IEndpointRouteBuilder app, params Assembly[] assemblies)
    {
        var definitions = assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => typeof(IEndpointDefinition).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
            .Select(Activator.CreateInstance)
            .Cast<IEndpointDefinition>();

        foreach (var definition in definitions)
            definition.Map(app);

        return app;
    }
}
