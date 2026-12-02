using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Project.Persistence;

public interface IDatabaseProvider
{
    void ConfigureOptions(DbContextOptionsBuilder options, string connectionString);
    void ConfigureSourceKeys(PropertyBuilder<long> processId, PropertyBuilder<long> validationRequestId);
    void ConfigureHistoryKey(PropertyBuilder<long> historyId);
}
