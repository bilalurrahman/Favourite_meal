namespace FavoriteMeals.Api.Domain;

/// <summary>A meal saved in the Favorites table.</summary>
public sealed record Favorite(
    string MealId,
    string Name,
    string? Category,
    string? Area,
    string? ThumbnailUrl,
    DateTimeOffset AddedAtUtc)
{
    public static Favorite From(MealSummary meal, DateTimeOffset addedAtUtc) =>
        new(meal.MealId, meal.Name, meal.Category, meal.Area, meal.ThumbnailUrl, addedAtUtc);
}
