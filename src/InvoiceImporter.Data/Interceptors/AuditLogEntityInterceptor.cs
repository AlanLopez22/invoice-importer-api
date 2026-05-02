namespace InvoiceImporter.Data.Interceptors;

public class AuditLogEntityInterceptor(IUserIdentity user, TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context == null)
        {
            return base.SavingChanges(eventData, InterceptionResult<int>.SuppressWithResult(0));
        }

        var applicationDbContext = (ApplicationDbContext)eventData.Context;
        var auditEntries = OnBeforeSaveChanges(applicationDbContext);
        var interceptionResult = base.SavingChanges(eventData, result);
        OnAfterSaveChanges(applicationDbContext, auditEntries);

        return interceptionResult;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context == null)
        {
            return base.SavingChanges(eventData, InterceptionResult<int>.SuppressWithResult(0));
        }

        var applicationDbContext = (ApplicationDbContext)eventData.Context;
        var auditEntries = OnBeforeSaveChanges(applicationDbContext);
        var interceptionResult = await base.SavingChangesAsync(eventData, result, cancellationToken);
        OnAfterSaveChanges(applicationDbContext, auditEntries);

        return interceptionResult;
    }

    private List<AuditEntry> OnBeforeSaveChanges(ApplicationDbContext? context)
    {
        if (context == null)
        {
            return [];
        }

        context.ChangeTracker.DetectChanges();
        var auditEntries = new List<AuditEntry>();
        var userId = GetUserId();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog || entry.State == EntityState.Detached || entry.State == EntityState.Unchanged)
            {
                continue;
            }

            var auditEntry = new AuditEntry(entry)
            {
                EntityName = entry.Entity.GetType().Name,
                Action = ""
            };
            auditEntries.Add(auditEntry);

            foreach (var property in entry.Properties)
            {
                var propertyName = property.Metadata.Name;
                if (property.IsTemporary)
                {
                    auditEntry.TemporaryProperties.Add(property);
                    continue;
                }

                switch (entry.State)
                {
                    case EntityState.Added:
                        auditEntry.NewValues[propertyName] = property.CurrentValue;
                        auditEntry.Action = "Added";
                        break;

                    case EntityState.Deleted:
                        auditEntry.OldValues[propertyName] = property.OriginalValue;
                        auditEntry.Action = "Deleted";
                        break;

                    case EntityState.Modified:
                        if (property.IsModified)
                        {
                            auditEntry.OldValues[propertyName] = property.OriginalValue;
                            auditEntry.NewValues[propertyName] = property.CurrentValue;
                            auditEntry.Action = "Modified";
                        }
                        break;
                }
            }
        }

        foreach (var auditEntry in auditEntries.Where(_ => !_.HasTemporaryProperties))
        {
            context.AuditLogs.Add(auditEntry.ToAuditLog(userId, timeProvider.GetUtcNow()));
        }

        return [.. auditEntries.Where(_ => _.HasTemporaryProperties)];
    }

    private void OnAfterSaveChanges(ApplicationDbContext context, List<AuditEntry> auditEntries)
    {
        if (auditEntries == null || auditEntries.Count == 0)
        {
            return;
        }

        var userId = GetUserId();

        foreach (var auditEntry in auditEntries)
        {
            foreach (var prop in auditEntry.TemporaryProperties)
            {
                if (prop.Metadata.IsPrimaryKey())
                {
                    auditEntry.KeyValues[prop.Metadata.Name] = prop.CurrentValue;
                }
                else
                {
                    auditEntry.NewValues[prop.Metadata.Name] = prop.CurrentValue;
                }
            }

            context.AuditLogs.Add(auditEntry.ToAuditLog(userId, timeProvider.GetUtcNow()));
        }
    }

    private Guid GetUserId()
    {
        var subjectId = user.GetIdentity().GetSubjectId();

        if (Guid.TryParse(subjectId, out var userId))
        {
            return userId;
        }

        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(subjectId));
        return new Guid(hash[..16]);
    }
}
