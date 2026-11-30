using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Project.Auditing.EntityFrameworkCore;

public abstract class AuditedDbContext(DbContextOptions options, TimeProvider timeProvider) : DbContext(options)
{
    protected static void ConfigureAuditHistory(ModelBuilder builder, Action<PropertyBuilder<long>> configureHistoryId) =>
        HistoryModel.Configure(builder, configureHistoryId);

    public Task<TEntity[]> GetHistoryAsync<TEntity, TKey>(TKey id, CancellationToken cancellationToken = default)
        where TEntity : class, IAuditing, new() =>
        HistoryReader.GetHistoryAsync<TEntity, TKey>(this, id, cancellationToken);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        List<EntityEntry> snapshots = [];
        try
        {
            HistoryWriter.StageHistory(this, timeProvider, snapshots);
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch
        {
            HistoryWriter.DetachHistory(snapshots);
            throw;
        }
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        List<EntityEntry> snapshots = [];
        try
        {
            HistoryWriter.StageHistory(this, timeProvider, snapshots);
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch
        {
            HistoryWriter.DetachHistory(snapshots);
            throw;
        }
    }
}
