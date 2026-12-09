using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Project.Auditing.EntityFrameworkCore.History;

internal static class HistoryModel
{
    internal const string HistoryIdFieldName = "HistoryId";

    // Keep the EF entity name, SQL table name, and read/write lookups in agreement.
    internal static string HistoryTableNameBuilder(string entityName) => entityName + "_History";

    // Register a history table for each entity that opts into auditing.
    internal static void Configure(ModelBuilder modelBuilder, Action<PropertyBuilder<long>> configureHistoryId)
    {
        // Materialize the source list because adding history entities changes the model.
        var sources = modelBuilder.Model.GetEntityTypes()
            .Where(entity => typeof(IAuditing).IsAssignableFrom(entity.ClrType))
            .ToArray();

        foreach (var source in sources)
            BuildHistoryTable(modelBuilder, source, configureHistoryId);
    }

    // Use a dictionary-backed table so adding an audited entity requires no separate history class.
    private static void BuildHistoryTable(ModelBuilder modelBuilder, IMutableEntityType source,
        Action<PropertyBuilder<long>> configureHistoryId)
    {
        var tableName = HistoryTableNameBuilder(source.ClrType.Name);
        var parentId = SourceKey(source).GetColumnName(SourceTable(source))!;

        var history = modelBuilder.SharedTypeEntity<Dictionary<string, object>>(tableName)
            .ToTable(tableName, source.GetSchema());

        ConfigureSnapshotColumns(history, source);
        // Each source ID can have many snapshots, so each history row needs its own key.
        configureHistoryId(history.IndexerProperty<long>(HistoryIdFieldName).ValueGeneratedOnAdd());
        history.HasKey(HistoryIdFieldName);
        HistoryMetadata.Configure(history);
        // Support lookups by source ID and return snapshots in history ID order.
        history.HasIndex(parentId, HistoryIdFieldName);
    }

    // Create a history column for each mapped source property.
    private static void ConfigureSnapshotColumns(EntityTypeBuilder<Dictionary<string, object>> history,
        IReadOnlyEntityType source)
    {
        foreach (var (property, column) in SnapshotColumns(source))
            ConfigureSnapshotColumn(history, property, column);
    }

    // Copy the column facets and value converter needed to round-trip the source value.
    private static void ConfigureSnapshotColumn(EntityTypeBuilder<Dictionary<string, object>> history,
        IReadOnlyProperty property, string column)
    {
        var snapshot = history.IndexerProperty(property.ClrType, column)
            .IsRequired(!property.IsNullable)
            .HasConversion(property.GetValueConverter())
            .HasColumnType(property.GetColumnType());

        if (property.GetMaxLength() is { } length)
            snapshot.HasMaxLength(length);

        if (property.IsUnicode() is { } unicode)
            snapshot.IsUnicode(unicode);

        if (property.GetPrecision() is not { } precision)
            return;

        if (property.GetScale() is { } scale)
            snapshot.HasPrecision(precision, scale);
        else
            snapshot.HasPrecision(precision);
    }

    // Share the same scalar column mapping across model setup, snapshot writes, and history reads.
    internal static IEnumerable<(IReadOnlyProperty Property, string Column)> SnapshotColumns(IReadOnlyEntityType source)
    {
        var table = SourceTable(source);
        foreach (var property in source.GetProperties())
        {
            if (property.GetColumnName(table) is { } column)
                yield return (property, column);
        }
    }

    // Resolve the table and schema because EF column names are specific to their table mapping.
    internal static StoreObjectIdentifier SourceTable(IReadOnlyEntityType source) =>
        StoreObjectIdentifier.Table(source.GetTableName()
            ?? throw new InvalidOperationException($"{source.Name} must map to a table for audit history."),
            source.GetSchema());

    // Require one key column because the history lookup accepts a single source ID.
    internal static IReadOnlyProperty SourceKey(IReadOnlyEntityType source) =>
        source.FindPrimaryKey()?.Properties is [var key] ? key :
            throw new InvalidOperationException($"{source.Name} must have a single-column audit key.");
}
