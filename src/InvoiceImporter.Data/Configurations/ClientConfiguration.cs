using InvoiceImporter.Domain.Clients;

namespace InvoiceImporter.Data.Configurations;

public sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("Clients");

        builder.HasIndex(c => c.TaxId).IsUnique();

        builder.Property(c => c.TaxId).IsRequired().HasMaxLength(13);
        builder.Property(c => c.Name).IsRequired().HasMaxLength(300);
        builder.Property(c => c.TaxRegime).IsRequired().HasMaxLength(10);
        builder.Property(c => c.PostalCode).IsRequired().HasMaxLength(10);
        builder.Property(c => c.Email).HasMaxLength(256);
        builder.Property(c => c.Phone).HasMaxLength(20);

        builder.OwnsOne(c => c.Address, a =>
        {
            a.Property(x => x.Street).HasMaxLength(200);
            a.Property(x => x.ExteriorNumber).HasMaxLength(20);
            a.Property(x => x.InteriorNumber).HasMaxLength(20);
            a.Property(x => x.Neighborhood).HasMaxLength(100);
            a.Property(x => x.City).HasMaxLength(100);
            a.Property(x => x.State).HasMaxLength(100);
            a.Property(x => x.Country).HasMaxLength(100).HasDefaultValue("Mexico");
        });
    }
}
