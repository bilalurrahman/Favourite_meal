using Dapper;
using FavoriteMeals.Api.Domain;

namespace FavoriteMeals.Api.Data;

/// <summary>All SQL for the Favorites table. Parameters only, one connection per call.</summary>
public sealed class FavoritesRepository(SqliteConnectionFactory connectionFactory) : IFavoritesRepository
{
    public async Task<IReadOnlySet<string>> GetFavoriteIdsAsync(
        IReadOnlyCollection<string> mealIds,
        CancellationToken cancellationToken)
    {
        if (mealIds.Count == 0)
        {
            return new HashSet<string>();
        }

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var favoriteIds = await connection.QueryAsync<string>(new CommandDefinition(
            "SELECT MealId FROM Favorites WHERE MealId IN @MealIds",
            new { MealIds = mealIds },
            cancellationToken: cancellationToken));

        return favoriteIds.ToHashSet(StringComparer.Ordinal);
    }

    public async Task<bool> ExistsAsync(string mealId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM Favorites WHERE MealId = @MealId)",
            new { MealId = mealId },
            cancellationToken: cancellationToken));
    }

    public async Task<bool> TryAddAsync(Favorite favorite, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO Favorites (MealId, Name, Category, Area, ThumbnailUrl, AddedAtUtc)
            VALUES (@MealId, @Name, @Category, @Area, @ThumbnailUrl, @AddedAtUtc)
            ON CONFLICT (MealId) DO NOTHING
            """,
            new
            {
                favorite.MealId,
                favorite.Name,
                favorite.Category,
                favorite.Area,
                favorite.ThumbnailUrl,
                AddedAtUtc = UtcTimestamp.ToText(favorite.AddedAtUtc),
            },
            cancellationToken: cancellationToken));

        return inserted == 1;
    }

    public async Task<IReadOnlyList<Favorite>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<FavoriteRow>(new CommandDefinition(
            """
            SELECT MealId, Name, Category, Area, ThumbnailUrl, AddedAtUtc
            FROM Favorites
            ORDER BY AddedAtUtc DESC, rowid DESC
            """,
            cancellationToken: cancellationToken));

        return [.. rows.Select(row => row.ToFavorite())];
    }

    public async Task<bool> DeleteAsync(string mealId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var deleted = await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM Favorites WHERE MealId = @MealId",
            new { MealId = mealId },
            cancellationToken: cancellationToken));

        return deleted == 1;
    }

    /// <summary>A Favorites row as stored, with <c>AddedAtUtc</c> still as text.</summary>
    private sealed class FavoriteRow
    {
        public string MealId { get; init; } = "";
        public string Name { get; init; } = "";
        public string? Category { get; init; }
        public string? Area { get; init; }
        public string? ThumbnailUrl { get; init; }
        public string AddedAtUtc { get; init; } = "";

        public Favorite ToFavorite() =>
            new(MealId, Name, Category, Area, ThumbnailUrl, UtcTimestamp.Parse(AddedAtUtc));
    }
}
