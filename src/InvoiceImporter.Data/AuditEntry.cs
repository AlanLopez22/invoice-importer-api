namespace InvoiceImporter.Data;
public class AuditEntry(EntityEntry entry)
{
    public EntityEntry Entry { get; } = entry;
    public required string EntityName { get; set; }
    public required string Action { get; set; }
    public Dictionary<string, object?> KeyValues { get; } = [];
    public Dictionary<string, object?> OldValues { get; } = [];
    public Dictionary<string, object?> NewValues { get; } = [];
    public IList<PropertyEntry> TemporaryProperties { get; } = [];
    public bool HasTemporaryProperties => TemporaryProperties.Count != 0;

    public AuditLog ToAuditLog(Guid userId, DateTimeOffset timestamp) => new()
    {
        Id = Guid.NewGuid(),
        EntityName = EntityName,
        Action = Action,
        KeyValues = JsonSerializer.Serialize(KeyValues),
        OldValues = JsonSerializer.Serialize(OldValues),
        NewValues = JsonSerializer.Serialize(NewValues),
        Timestamp = timestamp,
        UserId = userId
    };
}