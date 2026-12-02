using Project.Api.Hosting;
using Project.Persistence;
using Project.Persistence.PostgreSql;

namespace Project.Api.Extensions;

internal static class ApiConfigurationExtensions
{
    private const string ApiTitle = "API Response Examples";

    public static IServiceCollection AddExampleApi(this IServiceCollection services, IConfiguration configuration)
    {
        var providerName = configuration["Database:Provider"] ?? "PostgreSql";
        IDatabaseProvider databaseProvider = providerName.Equals("PostgreSql", StringComparison.OrdinalIgnoreCase)
            ? new PostgreSqlDatabaseProvider()
            : throw new InvalidOperationException($"Unsupported database provider '{providerName}'.");
        var connectionString = configuration.GetConnectionString("ProcessDatabase")
            ?? throw new InvalidOperationException("ConnectionStrings:ProcessDatabase is required.");

        services.AddProjectPersistence(databaseProvider, connectionString);

        return services.AddProjectApi(ApiTitle, options =>
        {
            options.OperationFilter<UnexpectedErrorExampleFilter>();
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Project.Api.xml"));
        });
    }

    public static WebApplication UseExampleApi(this WebApplication app) => app.UseProjectApi(ApiTitle);
}
