using InvoiceImporter.Domain.Clients;
using InvoiceImporter.Domain.Invoices;

namespace InvoiceImporter.Data;

public class ApplicationDbContext : DbContext
{
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<Client> Clients { get; set; }
    public DbSet<Invoice> Invoices { get; set; }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
    {
        ChangeTracker.LazyLoadingEnabled = false;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
        var entities = modelBuilder.Model
            .GetEntityTypes()
            .Where(w => !IsFromType(w.ClrType, typeof(ValueObject)) && !IsFromType(w.ClrType, typeof(BaseEvent)));

        foreach (var entity in entities)
        {
            var type = entity.ClrType;
            modelBuilder.Entity(type).Ignore(nameof(IEntity.DomainEvents));

            if (type.GetInterfaces().Any(i => IsClosedTypeOf(i, typeof(IStatus<>))))
            {
                modelBuilder.Entity(type).HasIndex(nameof(IStatus<string>.Status));
            }

            if (type.GetInterfaces().Any(i => IsClosedTypeOf(i, typeof(IAuditableEntity))))
            {
                modelBuilder.Entity(type).HasIndex(nameof(IAuditableEntity.CreatedOn));
                modelBuilder.Entity(type).HasIndex(nameof(IAuditableEntity.CreatedBy));
                modelBuilder.Entity(type).HasIndex(nameof(IAuditableEntity.UpdatedOn));
                modelBuilder.Entity(type).HasIndex(nameof(IAuditableEntity.UpdatedBy));
            }
        }
    }



    private static bool IsClosedTypeOf(Type type, Type genericInterfaceType)
    {
        return type.IsGenericType &&
               type.GetGenericTypeDefinition() == genericInterfaceType;
    }

    private static bool IsFromType(Type type, Type anotherType)
    {
        return type.IsSubclassOf(anotherType) || 
               type.IsAssignableFrom(anotherType);
    }
}
