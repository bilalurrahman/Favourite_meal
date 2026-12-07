using FavoriteMeals.Api.Services;

namespace FavoriteMeals.Api.Contracts;

/// <summary>The meal object from spec section 4.</summary>
public sealed record MealResponse(
    string MealId,
    string Name,
    string? Category,
    string? Area,
    string? ThumbnailUrl,
    bool IsFavorite)
{
    public static MealResponse From(MealSearchResult result) =>
        new(
            result.Meal.MealId,
            result.Meal.Name,
            result.Meal.Category,
            result.Meal.Area,
            result.Meal.ThumbnailUrl,
            result.IsFavorite);
}
