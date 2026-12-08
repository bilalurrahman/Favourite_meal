using FavoriteMeals.Api.Domain;

namespace FavoriteMeals.Api.Contracts;

/// <summary>The favorite shape from spec section 4: the meal with <c>addedAtUtc</c> and without <c>isFavorite</c>.</summary>
public sealed record FavoriteResponse(
    string MealId,
    string Name,
    string? Category,
    string? Area,
    string? ThumbnailUrl,
    string AddedAtUtc)
{
    public static FavoriteResponse From(Favorite favorite) =>
        new(
            favorite.MealId,
            favorite.Name,
            favorite.Category,
            favorite.Area,
            favorite.ThumbnailUrl,
            UtcTimestamp.ToText(favorite.AddedAtUtc));
}
