using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Project.Auditing.EntityFrameworkCore.History;

internal static class HistoryModel
{
    internal static string HistoryTableNameBuilder(string entityName) => entityName + "_History";
    internal static string HistoryCreationDateField => "HistoryCreationDate";
    internal static string HistoryIdFieldName => "HistoryId";
    internal static void Configure(ModelBuilder modelBuilder, Action<PropertyBuilder<long>> configureHistoryId)
    {
        var sources = modelBuilder.Model.GetEntityTypes()
            .Where(entity => typeof(IAuditing).IsAssignableFrom(entity.ClrType))
            .ToArray();

        foreach (var source in sources)
            BuildHistoryTable(modelBuilder, source, configureHistoryId);
    }

    private static void BuildHistoryTable(ModelBuilder modelBuilder, IMutableEntityType source,
        Action<PropertyBuilder<long>> configureHistoryId)
    {
        var entityName = source.ClrType.Name;
        var tableName = HistoryTableNameBuilder(entityName);
        var sourceTable = SourceTable(source);
        var key = SourceKey(source);
        var parentId = key.GetColumnName(sourceTable)!;

        var history = modelBuilder.SharedTypeEntity<Dictionary<string, object>>(tableName)
            .ToTable(tableName, source.GetSchema());

        ConfigureSnapshotColumns(history, source, sourceTable);
        configureHistoryId(history.IndexerProperty<long>(HistoryIdFieldName).ValueGeneratedOnAdd());
        history.HasKey(HistoryIdFieldName);
        history.IndexerProperty<DateTime>(HistoryCreationDateField);
        history.HasIndex(parentId, HistoryIdFieldName);
    }

    private static void ConfigureSnapshotColumns(EntityTypeBuilder<Dictionary<string, object>> history,
        IReadOnlyEntityType source, StoreObjectIdentifier table)
    {
        foreach (var property in source.GetProperties())
        {
            if (property.GetColumnName(table) is { } column)
                history.IndexerProperty(property.ClrType, column).IsRequired(!property.IsNullable);
        }
    }

    internal static StoreObjectIdentifier SourceTable(IReadOnlyEntityType source) =>
        StoreObjectIdentifier.Table(source.GetTableName()
            ?? throw new InvalidOperationException($"{source.Name} must map to a table for audit history."),
            source.GetSchema());

    internal static IReadOnlyProperty SourceKey(IReadOnlyEntityType source) =>
        source.FindPrimaryKey()?.Properties is [var key] ? key :
            throw new InvalidOperationException($"{source.Name} must have a single-column audit key.");
}
