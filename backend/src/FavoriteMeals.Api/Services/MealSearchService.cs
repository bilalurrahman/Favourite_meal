using FavoriteMeals.Api.Data;
using FavoriteMeals.Api.Domain;
using FavoriteMeals.Api.MealDb;

namespace FavoriteMeals.Api.Services;

public sealed record MealSearchResult(MealSummary Meal, bool IsFavorite);

public sealed class MealSearchService(IMealDbClient mealDb, IFavoritesRepository favorites)
{
    /// <summary>
    /// Searches TheMealDB and marks the meals that are already favorites.
    /// Keeps TheMealDB's order.
    /// </summary>
    public async Task<IReadOnlyList<MealSearchResult>> SearchAsync(
        string text,
        CancellationToken cancellationToken)
    {
        var meals = await mealDb.SearchByNameAsync(text, cancellationToken);
        var favoriteIds = await favorites.GetFavoriteIdsAsync(
            [.. meals.Select(meal => meal.MealId)],
            cancellationToken);

        return [.. meals.Select(meal => new MealSearchResult(meal, favoriteIds.Contains(meal.MealId)))];
    }
}
