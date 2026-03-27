namespace InvoiceImporter.Domain;
public interface IAuditableEntity
{
    Guid CreatedBy { get; set; }
    DateTimeOffset CreatedOn { get; set; }
    Guid? UpdatedBy { get; set; }
    DateTimeOffset? UpdatedOn { get; set; }
}

