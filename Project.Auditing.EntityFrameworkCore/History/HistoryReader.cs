using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using static Project.Auditing.EntityFrameworkCore.History.HistoryModel;

namespace Project.Auditing.EntityFrameworkCore.History;

internal static class HistoryReader
{
    internal static Task<TEntity[]> GetHistoryAsync<TEntity, TKey>(DbContext context, TKey id, CancellationToken cancellationToken = default)
        where TEntity : class, IAuditing, new()
    {
        var source = context.Model.FindEntityType(typeof(TEntity))
            ?? throw new InvalidOperationException($"{typeof(TEntity).Name} is not mapped.");
        var table = SourceTable(source);
        var key = SourceKey(source);
        if (key.ClrType != typeof(TKey))
            throw new ArgumentException($"The history key for {source.ClrType.Name} must be {key.ClrType.Name}.", nameof(id));

        var keyColumn = key.GetColumnName(table)!;
        return context.Set<Dictionary<string, object>>(HistoryTableNameBuilder(source.ClrType.Name))
            .AsNoTracking()
            .Where(row => object.Equals(EF.Property<TKey>(row, keyColumn), id))
            .OrderBy(row => EF.Property<long>(row, HistoryIdFieldName))
            .Select(CreateHistoryProjection<TEntity>(source, table))
            .ToArrayAsync(cancellationToken);
    }

    private static Expression<Func<Dictionary<string, object>, TEntity>> CreateHistoryProjection<TEntity>(
        IEntityType source, StoreObjectIdentifier table) where TEntity : new()
    {
        var row = Expression.Parameter(typeof(Dictionary<string, object>), "row");
        var bindings = new List<MemberBinding>();

        foreach (var property in source.GetProperties())
        {
            if (property.GetColumnName(table) is not { } column)
                continue;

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
