namespace FavoriteMeals.Api.Domain;

/// <summary>
/// The fields of a TheMealDB meal that this app uses. Blank upstream values are null.
/// </summary>
public sealed record MealSummary(
    string MealId,
    string Name,
    string? Category,
    string? Area,
    string? ThumbnailUrl);
