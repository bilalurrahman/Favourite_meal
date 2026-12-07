namespace FavoriteMeals.Api.Contracts;

/// <summary>The body of every error response: <c>{ "code": "...", "message": "..." }</c>.</summary>
public sealed record ErrorResponse(string Code, string Message);
