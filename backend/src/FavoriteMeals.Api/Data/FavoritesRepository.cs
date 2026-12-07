using Dapper;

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
}
