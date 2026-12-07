using FavoriteMeals.Api.Domain;

namespace FavoriteMeals.Api.MealDb;

/// <summary>
/// The only way the app talks to TheMealDB.
/// Failures throw <see cref="MealDbUnavailableException"/>.
/// </summary>
public interface IMealDbClient
{
    Task<IReadOnlyList<MealSummary>> SearchByNameAsync(string text, CancellationToken cancellationToken);
}
