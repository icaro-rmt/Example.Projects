using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore;
using static Project.Auditing.EntityFrameworkCore.History.HistoryModel;

namespace Project.Auditing.EntityFrameworkCore.History;

internal static class HistoryWriter
{
    private static Dictionary<string, object> CreateSnapshot(EntityEntry entry, DateTime timestamp)
    {
        var source = entry.Metadata;
        var sourceTable = SourceTable(source);
        var key = SourceKey(source);
        if (entry.Property(key.Name).IsTemporary)
            throw new InvalidOperationException($"Audit history requires a final key for {source.ClrType.Name}.");
        
        var values = entry.State == EntityState.Deleted ? entry.OriginalValues : entry.CurrentValues;
        var snapshot = values.Properties
            .Select(property => (Property: property, Column: property.GetColumnName(sourceTable)))
            .Where(mapping => mapping.Column is not null)
            .ToDictionary(mapping => mapping.Column!, mapping => values[mapping.Property]!);
        snapshot.Add(HistoryCreationDateField, timestamp);

        return snapshot;
    }

    internal static void StageHistory(DbContext context, TimeProvider clock, List<EntityEntry> snapshots)
    {
        var changes = context.ChangeTracker.Entries<IAuditing>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToArray();

        if (changes.Length == 0)
        {
            return;
        }

        var timestamp = clock.GetUtcNow().UtcDateTime;
        foreach (var change in changes)
        {
            var snapshot = CreateSnapshot(change, timestamp);
            snapshots.Add(context.Set<Dictionary<string, object>>(HistoryTableNameBuilder(change.Metadata.ClrType.Name)).Add(snapshot));
        }
    }

    internal static void DetachHistory(List<EntityEntry> snapshots)
    {
        foreach (var snapshot in snapshots)
        {
            snapshot.State = EntityState.Detached;
        }
    }
}
