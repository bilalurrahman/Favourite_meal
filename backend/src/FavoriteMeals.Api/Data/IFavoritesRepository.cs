namespace FavoriteMeals.Api.Data;

public interface IFavoritesRepository
{
    /// <summary>Returns which of <paramref name="mealIds"/> are saved as favorites.</summary>
    Task<IReadOnlySet<string>> GetFavoriteIdsAsync(
        IReadOnlyCollection<string> mealIds,
        CancellationToken cancellationToken);
}
