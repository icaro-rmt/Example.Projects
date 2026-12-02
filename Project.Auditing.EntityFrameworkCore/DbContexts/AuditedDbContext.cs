using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Project.Auditing.EntityFrameworkCore.History;

namespace Project.Auditing.EntityFrameworkCore.DbContexts;

public abstract class AuditedDbContext(DbContextOptions options, TimeProvider timeProvider) : DbContext(options)
{
    protected static void ConfigureAuditHistory(ModelBuilder builder, Action<PropertyBuilder<long>> configureHistoryId) =>
        HistoryModel.Configure(builder, configureHistoryId);

    // <summary>
    // Gets the history of a given entity.
    // Param name="TEntity">The type of the entity that needs the following constraints:
    //- Is a class;
    //- Implements IAuditing;
    //- Has a parameterless constructor
    // </summary>
    public Task<TEntity[]> GetHistoryAsync<TEntity, TKey>(TKey id, CancellationToken cancellationToken = default)
        where TEntity : class, IAuditing, new ()
    {
        return HistoryReader.GetHistoryAsync<TEntity, TKey>(this, id, cancellationToken);
    }        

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
