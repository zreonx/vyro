using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Vyro.BuildingBlocks.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public string Provider { get; init; } = "PostgreSql";
    public string ConnectionString { get; init; } = string.Empty;
}

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddVyroModuleDbContext<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string schemaName)
        where TContext : ModuleDbContext
    {
        var dbOptions = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>();
        var connectionString = !string.IsNullOrWhiteSpace(dbOptions?.ConnectionString)
            ? dbOptions.ConnectionString
            : configuration.GetConnectionString("DefaultConnection") ?? string.Empty;

        var useSqlite = string.Equals(dbOptions?.Provider, "Sqlite", StringComparison.OrdinalIgnoreCase)
            || connectionString.TrimStart().StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase);

        services.AddDbContext<TContext>(options =>
        {
            if (useSqlite)
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseNpgsql(connectionString, npgsql =>
                    npgsql.MigrationsHistoryTable("__ef_migrations_history", schemaName));
            }
        });

        return services;
    }
}
