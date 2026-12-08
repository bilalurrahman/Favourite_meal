using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using FavoriteMeals.Api.Contracts;
using FavoriteMeals.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FavoriteMeals.Api.Controllers;

[ApiController]
[Route("api/favorites")]
public sealed class FavoritesController(FavoritesService favoritesService) : ControllerBase
{
    private const int MaxMealIdLength = 10;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FavoriteResponse>>> List(CancellationToken cancellationToken)
    {
        var favorites = await favoritesService.ListAsync(cancellationToken);
        return Ok(favorites.Select(FavoriteResponse.From).ToList());
    }

    [HttpDelete("{mealId}")]
    public async Task<IActionResult> Remove(string mealId, CancellationToken cancellationToken) =>
        await favoritesService.RemoveAsync(mealId, cancellationToken)
            ? NoContent()
            : NotFound(new ErrorResponse(
                ErrorCodes.FavoriteNotFound,
                "This meal is not in your favorites."));

    [HttpPost]
    public async Task<ActionResult<FavoriteResponse>> Add(
        // Allow lets a request with no body reach the check below, so it gets INVALID_REQUEST too.
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AddFavoriteRequest? request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest(ErrorResponse.InvalidBody);
        }

        if (!IsMealId(request.MealId))
        {
            return BadRequest(new ErrorResponse(
                ErrorCodes.InvalidRequest,
                $"mealId must be 1 to {MaxMealIdLength} digits."));
        }

        var result = await favoritesService.AddAsync(request.MealId, cancellationToken);
        return result switch
        {
            AddFavoriteResult.Added added =>
                StatusCode(StatusCodes.Status201Created, FavoriteResponse.From(added.Favorite)),
            AddFavoriteResult.AlreadyFavorite =>
                Conflict(new ErrorResponse(
                    ErrorCodes.AlreadyFavorite,
                    "This meal is already in your favorites.")),
            AddFavoriteResult.MealNotFound =>
                NotFound(new ErrorResponse(
                    ErrorCodes.MealNotFound,
                    "This meal could not be found.")),
            _ => throw new UnreachableException($"Unknown result {result}."),
        };
    }

    /// <summary>1 to 10 of the digits 0-9.</summary>
    private static bool IsMealId([NotNullWhen(true)] string? value) =>
        value is { Length: >= 1 and <= MaxMealIdLength } && value.All(char.IsAsciiDigit);
}
