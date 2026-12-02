using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Project.Persistence.PostgreSql;

public sealed class PostgreSqlDatabaseProvider : IDatabaseProvider
{
    public void ConfigureOptions(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, postgres =>
            postgres.MigrationsAssembly(typeof(PostgreSqlDatabaseProvider).Assembly.GetName().Name));

    public void ConfigureSourceKeys(PropertyBuilder<long> processId, PropertyBuilder<long> validationRequestId)
    {
        processId.UseHiLo("ProcessIds");
        validationRequestId.UseHiLo("ValidationRequestId");
    }

    public void ConfigureHistoryKey(PropertyBuilder<long> historyId) =>
        historyId.UseIdentityByDefaultColumn();
}
