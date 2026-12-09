using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Project.Auditing.EntityFrameworkCore.History;

internal static class HistoryMetadata
{
    private const string CreationDate = "HistoryCreationDate";

    internal static void Configure(EntityTypeBuilder<Dictionary<string, object>> history)
    {
        history.IndexerProperty<DateTime>(CreationDate);
    }

    internal static void Populate(Dictionary<string, object> snapshot, DateTime timestamp)
    {
        snapshot.Add(CreationDate, timestamp);
    }
}
