using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using static Project.Auditing.EntityFrameworkCore.History.HistoryModel;

namespace Project.Auditing.EntityFrameworkCore.History;

internal static class HistoryReader
{
    // Load snapshots for one source ID in history ID order and return them as detached entities.
    internal static Task<TEntity[]> GetHistoryAsync<TEntity, TKey>(
        DbContext context, TKey id, CancellationToken cancellationToken = default)
        where TEntity : class, IAuditing, new()
    {
        var source = context.Model.FindEntityType(typeof(TEntity))
            ?? throw new InvalidOperationException($"{typeof(TEntity).Name} is not mapped.");
        var key = SourceKey(source);
        if (key.ClrType != typeof(TKey))
            throw new ArgumentException($"The history key for {source.ClrType.Name} must be {key.ClrType.Name}.", nameof(id));

        var keyColumn = key.GetColumnName(SourceTable(source))!;
        return context.Set<Dictionary<string, object>>(HistoryTableNameBuilder(source.ClrType.Name))
            .AsNoTracking()
            .Where(row => object.Equals(EF.Property<TKey>(row, keyColumn), id))
            .OrderBy(row => EF.Property<long>(row, HistoryIdFieldName))
            .Select(CreateHistoryProjection<TEntity>(source))
            .ToArrayAsync(cancellationToken);
    }

    // Build an EF projection for dynamic column names so the query can select snapshot values directly.
    private static Expression<Func<Dictionary<string, object>, TEntity>> CreateHistoryProjection<TEntity>(
        IEntityType source) where TEntity : new()
    {
        var row = Expression.Parameter(typeof(Dictionary<string, object>), "row");
        var bindings = new List<MemberBinding>();

        foreach (var (property, column) in SnapshotColumns(source))
        {
            // A CLR snapshot can only restore values through a setter or a writable field.
            var member = property.PropertyInfo?.SetMethod is not null
                ? (MemberInfo)property.PropertyInfo
                : property.FieldInfo;
            if (member is null || member is FieldInfo { IsInitOnly: true })
                continue;

            var value = Expression.Call(typeof(EF), nameof(EF.Property), [property.ClrType],
                row, Expression.Constant(column));

            bindings.Add(Expression.Bind(member, value));
        }

        return Expression.Lambda<Func<Dictionary<string, object>, TEntity>>(
            Expression.MemberInit(Expression.New(typeof(TEntity)), bindings), row);
    }
}
