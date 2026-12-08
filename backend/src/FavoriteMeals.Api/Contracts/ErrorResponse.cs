namespace FavoriteMeals.Api.Contracts;

/// <summary>The body of every error response: <c>{ "code": "...", "message": "..." }</c>.</summary>
public sealed record ErrorResponse(string Code, string Message)
{
    /// <summary>A missing request body, or one that is not the expected JSON.</summary>
    public static ErrorResponse InvalidBody { get; } = new(
        ErrorCodes.InvalidRequest,
        """The request body must be JSON with a mealId, for example { "mealId": "52772" }.""");
}
