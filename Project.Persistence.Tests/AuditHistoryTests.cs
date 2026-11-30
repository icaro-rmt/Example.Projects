using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.ValueGeneration;
using Project.Api.Models;
using Project.Persistence.Models;
using Project.Persistence.PostgreSql;
using Xunit;

namespace Project.Persistence.Tests;

public sealed class AuditHistoryTests
{
    [Fact]
    public async Task SQLiteCanSaveAndReadHistory()
    {
        var provider = new SqliteDatabaseProvider();
        var options = new DbContextOptionsBuilder<DbContextProject>();
        provider.ConfigureOptions(options, "Data Source=:memory:");
        var clock = new CountingClock();
        await using var db = new DbContextProject(options.Options, clock, provider);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        await VerifyHistory(db, clock, assignKeys: true);
    }

    [PostgreSqlFact]
    public async Task PostgreSqlCanSaveAndReadHistory()
    {
        var connectionString = Environment.GetEnvironmentVariable("EXAMPLE_TEST_POSTGRES")!;
        var settings = new Npgsql.NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = $"example_audit_{Guid.NewGuid():N}"
        };
        var provider = new PostgreSqlDatabaseProvider();
        var options = new DbContextOptionsBuilder<DbContextProject>();
        provider.ConfigureOptions(options, settings.ConnectionString);
        var clock = new CountingClock();
        await using var db = new DbContextProject(options.Options, clock, provider);
        try
        {
            await db.Database.MigrateAsync();
            await VerifyHistory(db, clock, assignKeys: false);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static async Task VerifyHistory(DbContextProject db, CountingClock clock, bool assignKeys)
    {
        var process = new Process
        {
            Id = assignKeys ? 100 : 0, ClientNIF = "1", ClientName = "Client", ClientSector = "Sector",
            ClientCountryCode = "PT", Comments = "created",
            CreationDate = clock.Timestamp, UpdateDate = clock.Timestamp
        };
        var request = new ValidationRequest
        {
            Id = assignKeys ? 200 : 0, DocumentId = "original",
            CreationDate = clock.Timestamp, UpdateDate = clock.Timestamp
        };
        Assert.Empty(await db.GetHistoryAsync<Process, int>(process.Id));
        await db.AddRangeAsync(process, request);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => db.SaveChangesAsync(cancellation.Token));
        Assert.Equal(0, clock.Reads);

        var requestId = db.Entry(request).Property(row => row.Id);
        requestId.IsTemporary = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        Assert.Empty(db.ChangeTracker.Entries<Dictionary<string, object>>());
        requestId.IsTemporary = false;
        var readsBeforeSave = clock.Reads;

        Assert.Equal(4, await db.SaveChangesAsync(false));
        db.ChangeTracker.AcceptAllChanges();
        Assert.Equal(readsBeforeSave + 1, clock.Reads);
        var processTimestamp = await ReadHistoryTimestamp(db, "Process_History");
        var requestTimestamp = await ReadHistoryTimestamp(db, "ValidationRequest_History");
        Assert.Equal(clock.Timestamp.AddSeconds(readsBeforeSave), processTimestamp);
        Assert.Equal(processTimestamp, requestTimestamp);
        Assert.Equal(0, db.SaveChanges());
        Assert.Equal(readsBeforeSave + 1, clock.Reads);

        process.Comments = "updated";
        request.DocumentId = null!;
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal("created", Assert.Single(await db.GetHistoryAsync<Process, int>(process.Id)).Comments);
        Assert.Equal("original", Assert.Single(await db.GetHistoryAsync<ValidationRequest, long>(request.Id)).DocumentId);

        request.DocumentId = "updated";
        Assert.Equal(4, db.SaveChanges());
        db.RemoveRange(process, request);
        Assert.Equal(4, await db.SaveChangesAsync());
        Assert.Equal(new[] { "created", "updated", "updated" },
            (await db.GetHistoryAsync<Process, int>(process.Id)).Select(row => row.Comments));
        Assert.Equal(new[] { "original", "updated", "updated" },
            (await db.GetHistoryAsync<ValidationRequest, long>(request.Id)).Select(row => row.DocumentId));
    }

    private static Task<DateTime> ReadHistoryTimestamp(DbContextProject db, string table) =>
        db.Set<Dictionary<string, object>>(table)
            .Select(row => EF.Property<DateTime>(row, "HistoryCreationDate"))
            .SingleAsync();

    private sealed class CountingClock : TimeProvider
    {
        public DateTime Timestamp { get; } = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        public int Reads { get; private set; }
        public override DateTimeOffset GetUtcNow() => new(Timestamp.AddSeconds(Reads++));
    }

    private sealed class SqliteDatabaseProvider : IDatabaseProvider
    {
        public void ConfigureOptions(DbContextOptionsBuilder options, string connectionString) =>
            options.UseSqlite(connectionString);

        public void ConfigureSourceKeys(PropertyBuilder<int> processId, PropertyBuilder<long> validationRequestId)
        {
            processId.ValueGeneratedNever();
            validationRequestId.ValueGeneratedNever();
        }

        public void ConfigureHistoryKey(PropertyBuilder<long> historyId) =>
            historyId.HasValueGenerator<HistoryIdGenerator>();
    }

    private sealed class HistoryIdGenerator : ValueGenerator<long>
    {
        private long _lastId;

        public override bool GeneratesTemporaryValues => false;

        public override long Next(EntityEntry entry) => Interlocked.Increment(ref _lastId);
    }

    private sealed class PostgreSqlFactAttribute : FactAttribute
    {
        public PostgreSqlFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EXAMPLE_TEST_POSTGRES")))
                Skip = "Set EXAMPLE_TEST_POSTGRES to run against a PostgreSQL server with database creation privileges.";
        }
    }
}
