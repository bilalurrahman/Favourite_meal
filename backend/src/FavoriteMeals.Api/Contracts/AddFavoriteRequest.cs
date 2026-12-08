namespace FavoriteMeals.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/favorites</c>. Only the id is read: the backend looks the meal up
/// and never trusts a name or picture sent by the client (spec section 4).
/// </summary>
public sealed record AddFavoriteRequest(string? MealId);
