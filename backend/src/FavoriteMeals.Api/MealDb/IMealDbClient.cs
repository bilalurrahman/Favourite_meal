using FavoriteMeals.Api.Domain;

namespace FavoriteMeals.Api.MealDb;

/// <summary>
/// The only way the app talks to TheMealDB.
/// Failures throw <see cref="MealDbUnavailableException"/>.
/// </summary>
public interface IMealDbClient
{
    Task<IReadOnlyList<MealSummary>> SearchByNameAsync(string text, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the meal with this id, using the id TheMealDB answers with, or null when
    /// TheMealDB does not know the id.
    /// </summary>
    Task<MealSummary?> LookupByIdAsync(string mealId, CancellationToken cancellationToken);
}
