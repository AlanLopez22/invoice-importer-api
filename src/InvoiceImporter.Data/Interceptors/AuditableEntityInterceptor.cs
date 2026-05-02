namespace InvoiceImporter.Data.Interceptors;

public class AuditableEntityInterceptor(
    IUserIdentity user,
    TimeProvider dateTime) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        UpdateEntities(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        UpdateEntities(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public void UpdateEntities(DbContext? context)
    {
        if (context == null)
        {
            return;
        }

        // Force EF to evaluate snapshot diffs before iterating — needed for entities
        // with private-set properties (e.g. Invoice) where mutations aren't tracked eagerly.
        context.ChangeTracker.DetectChanges();

        var subjectId = user.GetIdentity().GetSubjectId();

        // Auth0 subjects are opaque strings like "auth0|507f1f77bcf86cd799439011" — not GUIDs.
        // Derive a deterministic GUID from the subject so the same user always maps to the same value.
        var userId = Guid.TryParse(subjectId, out var parsed)
            ? parsed
            : SubjectToGuid(subjectId);

        foreach (var entry in context.ChangeTracker.Entries<AuditableEntity>())
        {
            var utcNow = dateTime.GetUtcNow();

            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedBy = userId;
                entry.Entity.CreatedOn = utcNow;
            }
            else if (entry.State == EntityState.Modified || entry.HasChangedOwnedEntities())
            {
                entry.Entity.UpdatedBy = userId;
                entry.Entity.UpdatedOn = utcNow;
            }
        }
    }

    private static Guid SubjectToGuid(string subject)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(subject));
        return new Guid(hash[..16]);
    }
}

internal static class EntityEntryExtensions
{
    public static bool HasChangedOwnedEntities(this EntityEntry entry) =>
        entry.References.Any(r =>
            r.TargetEntry != null &&
            r.TargetEntry.Metadata.IsOwned() &&
            (r.TargetEntry.State == EntityState.Added || r.TargetEntry.State == EntityState.Modified));
}
