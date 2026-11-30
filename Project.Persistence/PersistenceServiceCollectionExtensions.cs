using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Project.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddProjectPersistence(
        this IServiceCollection services,
        IDatabaseProvider databaseProvider,
        string connectionString)
    {
        services.AddSingleton(databaseProvider);
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.AddDbContext<DbContextProject>(options =>
            databaseProvider.ConfigureOptions(options, connectionString));

        return services;
    }
}
