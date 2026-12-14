using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using static Project.Auditing.EntityFrameworkCore.History.HistoryModel;

namespace Project.Auditing.EntityFrameworkCore.History;

internal static class HistoryWriter
{
    internal static int SaveChanges(DbContext context, TimeProvider clock, Func<int> saveChanges)
    {
        List<EntityEntry> snapshots = [];
        try
        {
            StageHistory(context, clock, snapshots);
            return saveChanges();
        }
        catch
        {
            DetachHistory(snapshots);
            throw;
        }
    }

    internal static async Task<int> SaveChangesAsync(
        DbContext context, TimeProvider clock, Func<Task<int>> saveChanges, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        List<EntityEntry> snapshots = [];
        try
        {
            StageHistory(context, clock, snapshots);
            return await saveChanges();
        }
        catch
        {
            DetachHistory(snapshots);
            throw;
        }
    }

    // Capture tracked values under their history column names so EF can persist the snapshot.
    private static Dictionary<string, object> CreateSnapshot(EntityEntry entry, DateTime timestamp)
    {
        var source = entry.Metadata;
        var key = SourceKey(source);
        // The snapshot needs the permanent source ID before both rows are saved.
        if (entry.Property(key.Name).IsTemporary)
            throw new InvalidOperationException($"Audit history requires a final key for {source.ClrType.Name}.");

        // For a delete, capture the original tracked values even if the entity was edited before removal.
        var values = entry.State == EntityState.Deleted ? entry.OriginalValues : entry.CurrentValues;
        var snapshot = SnapshotColumns(source)
            .ToDictionary(mapping => mapping.Column, mapping => values[mapping.Property.Name]!);
        HistoryMetadata.Populate(snapshot, timestamp);

        return snapshot;
    }

    // Stage one snapshot per audited change so the same SaveChanges call persists both sets of rows.
    private static void StageHistory(DbContext context, TimeProvider clock, List<EntityEntry> snapshots)
    {
        // Materialize the changes before adding history entries to the tracker.
        var changes = context.ChangeTracker.Entries<IAuditing>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToArray();

        if (changes.Length == 0)
            return;

        // All snapshots staged for this save share one timestamp.
        var timestamp = clock.GetUtcNow().UtcDateTime;
        foreach (var change in changes)
        {
            var snapshot = CreateSnapshot(change, timestamp);
            var tableName = HistoryTableNameBuilder(change.Metadata.ClrType.Name);
            snapshots.Add(context.Set<Dictionary<string, object>>(tableName).Add(snapshot));
        }
    }

    // Remove snapshots from a failed save so a retry can rebuild them from the tracked source entries.
    private static void DetachHistory(List<EntityEntry> snapshots)
    {
        foreach (var snapshot in snapshots)
        {
            snapshot.State = EntityState.Detached;
        }
    }
}
