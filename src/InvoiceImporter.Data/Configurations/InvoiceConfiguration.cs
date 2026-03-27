using InvoiceImporter.Domain.Invoices;

namespace InvoiceImporter.Data.Configurations;

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");

        builder.HasIndex(i => i.FolioFiscal).IsUnique();

        builder.Property(i => i.FolioFiscal).IsRequired();
        builder.Property(i => i.CfdiVersion).IsRequired().HasMaxLength(5);
        builder.Property(i => i.IssuedAt).IsRequired();
        builder.Property(i => i.StampedAt).IsRequired();
        builder.Property(i => i.SubTotal).IsRequired().HasPrecision(18, 6);
        builder.Property(i => i.Total).IsRequired().HasPrecision(18, 6);
        builder.Property(i => i.Currency).IsRequired().HasMaxLength(3);
        builder.Property(i => i.VoucherType).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.PaymentMethod).IsRequired().HasMaxLength(10);
        builder.Property(i => i.PaymentScheme).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.IssuePostalCode).IsRequired().HasMaxLength(10);
        builder.Property(i => i.CfdiUsage).IsRequired().HasMaxLength(3);
        builder.Property(i => i.XmlStorageKey).HasMaxLength(500);
        builder.Property(i => i.PdfStorageKey).HasMaxLength(500);

        builder.HasOne(i => i.Client)
            .WithMany()
            .HasForeignKey(i => i.ClientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
