using Dapper;
using Microsoft.Data.Sqlite;

namespace FavoriteMeals.Api.Tests.Infrastructure;

/// <summary>
/// Test-only access to the Favorites table, for seeding rows and checking what was stored.
/// </summary>
public sealed class TestDatabase(string connectionString)
{
    public async Task InsertFavoriteAsync(FavoriteRow row)
    {
        await using var connection = await OpenAsync();
        await connection.ExecuteAsync(
            """
            INSERT INTO Favorites (MealId, Name, Category, Area, ThumbnailUrl, AddedAtUtc)
            VALUES (@MealId, @Name, @Category, @Area, @ThumbnailUrl, @AddedAtUtc)
            """,
            row);
    }

    public async Task<IReadOnlyList<FavoriteRow>> GetFavoritesAsync()
    {
        await using var connection = await OpenAsync();
        var rows = await connection.QueryAsync<FavoriteRow>(
            """
            SELECT MealId, Name, Category, Area, ThumbnailUrl, AddedAtUtc
            FROM Favorites
            ORDER BY rowid
            """);
        return rows.AsList();
    }

    public async Task<IReadOnlyList<ColumnInfo>> GetColumnsAsync(string tableName)
    {
        await using var connection = await OpenAsync();
        var columns = await connection.QueryAsync<ColumnInfo>(
            """
            SELECT name AS Name, type AS Type, "notnull" AS IsNotNull, pk AS IsPrimaryKey
            FROM pragma_table_info(@TableName)
            ORDER BY cid
            """,
            new { TableName = tableName });
        return columns.AsList();
    }

    private async Task<SqliteConnection> OpenAsync()
    {
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();
        return connection;
    }
}

public sealed record FavoriteRow
{
    public required string MealId { get; init; }
    public required string Name { get; init; }
    public string? Category { get; init; }
    public string? Area { get; init; }
    public string? ThumbnailUrl { get; init; }
    public required string AddedAtUtc { get; init; }
}

public sealed class ColumnInfo
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public bool IsNotNull { get; set; }
    public bool IsPrimaryKey { get; set; }
}
