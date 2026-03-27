namespace InvoiceImporter.Domain;
public class AuditLog : Entity
{
    public required string EntityName { get; set; }
    public required string Action { get; set; }
    public required string KeyValues { get; set; }
    public required string OldValues { get; set; }
    public required string NewValues { get; set; }
    public required DateTimeOffset Timestamp { get; set; }
    public required Guid UserId { get; set; }
}
