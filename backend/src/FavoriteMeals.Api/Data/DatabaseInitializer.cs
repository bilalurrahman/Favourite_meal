using Dapper;
using Microsoft.Data.Sqlite;

namespace FavoriteMeals.Api.Data;

/// <summary>
/// Creates the database file's folder and the Favorites table at startup.
/// </summary>
public sealed class DatabaseInitializer(SqliteConnectionFactory connectionFactory)
{
    private const string CreateFavoritesTableSql =
        """
        CREATE TABLE IF NOT EXISTS Favorites (
            MealId       TEXT NOT NULL PRIMARY KEY,
            Name         TEXT NOT NULL,
            Category     TEXT NULL,
            Area         TEXT NULL,
            ThumbnailUrl TEXT NULL,
            AddedAtUtc   TEXT NOT NULL
        )
        """;

    /// <summary>
    /// Makes a relative data source absolute against the app's content root, so the
    /// database location does not depend on the current working directory.
    /// </summary>
    public static string ResolveConnectionString(string connectionString, string contentRootPath)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (!Path.IsPathRooted(builder.DataSource))
        {
            builder.DataSource = Path.GetFullPath(Path.Combine(contentRootPath, builder.DataSource));
        }

        return builder.ToString();
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var dataSource = new SqliteConnectionStringBuilder(connectionFactory.ConnectionString).DataSource;
        var directory = Path.GetDirectoryName(dataSource);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(
            new CommandDefinition(CreateFavoritesTableSql, cancellationToken: cancellationToken));
    }
}
