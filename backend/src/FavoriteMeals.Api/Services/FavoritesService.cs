using FavoriteMeals.Api.Data;
using FavoriteMeals.Api.Domain;
using FavoriteMeals.Api.MealDb;

namespace FavoriteMeals.Api.Services;

/// <summary>What <see cref="FavoritesService.AddAsync"/> did.</summary>
public abstract record AddFavoriteResult
{
    private AddFavoriteResult()
    {
    }

    public sealed record Added(Favorite Favorite) : AddFavoriteResult;

    public sealed record AlreadyFavorite : AddFavoriteResult;

    public sealed record MealNotFound : AddFavoriteResult;
}

public sealed class FavoritesService(IMealDbClient mealDb, IFavoritesRepository favorites, TimeProvider time)
{
    /// <summary>
    /// Saves the meal TheMealDB has under <paramref name="mealId"/>. The name and picture
    /// always come from TheMealDB, never from the caller.
    /// </summary>
    public async Task<AddFavoriteResult> AddAsync(string mealId, CancellationToken cancellationToken)
    {
        // An existing favorite answers without calling TheMealDB (spec section 4).
        if (await favorites.ExistsAsync(mealId, cancellationToken))
        {
            return new AddFavoriteResult.AlreadyFavorite();
        }

        var meal = await mealDb.LookupByIdAsync(mealId, cancellationToken);
        if (meal is null)
        {
            return new AddFavoriteResult.MealNotFound();
        }

        // TheMealDB's id is stored, so 052772 is saved as 52772 (spec section 3).
        var favorite = Favorite.From(meal, time.GetUtcNow());

        // The insert also catches an id the check above could not see,
        // such as 052772 when 52772 is already saved.
        return await favorites.TryAddAsync(favorite, cancellationToken)
            ? new AddFavoriteResult.Added(favorite)
            : new AddFavoriteResult.AlreadyFavorite();
    }

    /// <summary>Every favorite, newest first. Reads only the database, never TheMealDB (US03-5).</summary>
    public Task<IReadOnlyList<Favorite>> ListAsync(CancellationToken cancellationToken) =>
        favorites.GetAllAsync(cancellationToken);

    /// <summary>Returns false when the meal is not a favorite. Never calls TheMealDB.</summary>
    public Task<bool> RemoveAsync(string mealId, CancellationToken cancellationToken) =>
        favorites.DeleteAsync(mealId, cancellationToken);
}
