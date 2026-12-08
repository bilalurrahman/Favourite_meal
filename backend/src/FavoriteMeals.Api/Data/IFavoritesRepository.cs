using FavoriteMeals.Api.Domain;

namespace FavoriteMeals.Api.Data;

public interface IFavoritesRepository
{
    /// <summary>Returns which of <paramref name="mealIds"/> are saved as favorites.</summary>
    Task<IReadOnlySet<string>> GetFavoriteIdsAsync(
        IReadOnlyCollection<string> mealIds,
        CancellationToken cancellationToken);

    Task<bool> ExistsAsync(string mealId, CancellationToken cancellationToken);

    /// <summary>Saves the favorite. Returns false, and changes nothing, when its id is already saved.</summary>
    Task<bool> TryAddAsync(Favorite favorite, CancellationToken cancellationToken);

    /// <summary>Every favorite, newest first. Favorites added at the same time: the later add first.</summary>
    Task<IReadOnlyList<Favorite>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Returns false when the meal is not a favorite.</summary>
    Task<bool> DeleteAsync(string mealId, CancellationToken cancellationToken);
}
