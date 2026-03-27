namespace InvoiceImporter.SharedKernel;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection ConfigureApplication(this IServiceCollection services, params Assembly[] assemblies)
    {
        return services
            .ConfigureDispatching(assemblies);
    }

    private static IServiceCollection ConfigureDispatching(this IServiceCollection services, Assembly[] assemblies)
    {
        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RequestValidationBehavior<,>));

        foreach (var assembly in assemblies)
        {
            services.RegisterHandlersFromAssembly(assembly, typeof(ICommandHandler<,>));
            services.RegisterHandlersFromAssembly(assembly, typeof(IQueryHandler<,>));
            services.RegisterHandlersFromAssembly(assembly, typeof(IDomainEventHandler<>));
        }

        return services;
    }

    private static void RegisterHandlersFromAssembly(this IServiceCollection services, Assembly assembly, Type openGenericInterface)
    {
        var handlerRegistrations = assembly.GetTypes()
            .Where(type => !type.IsAbstract && !type.IsInterface && !type.IsGenericTypeDefinition)
            .SelectMany(type => type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == openGenericInterface)
                .Select(i => new { ServiceType = i, ImplementationType = type }));

        foreach (var registration in handlerRegistrations)
        {
            services.AddScoped(registration.ServiceType, registration.ImplementationType);
        }
    }
}
