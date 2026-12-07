namespace FavoriteMeals.Api.Contracts;

/// <summary>The error codes from spec section 4.</summary>
public static class ErrorCodes
{
    public const string QueryTooShort = "QUERY_TOO_SHORT";
    public const string UpstreamUnavailable = "UPSTREAM_UNAVAILABLE";
    public const string MealNotFound = "MEAL_NOT_FOUND";
    public const string AlreadyFavorite = "ALREADY_FAVORITE";
    public const string FavoriteNotFound = "FAVORITE_NOT_FOUND";
    public const string InvalidRequest = "INVALID_REQUEST";
    public const string InternalError = "INTERNAL_ERROR";
}
