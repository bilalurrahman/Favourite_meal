using FavoriteMeals.Api.Contracts;
using FavoriteMeals.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FavoriteMeals.Api.Controllers;

[ApiController]
[Route("api/meals")]
public sealed class MealsController(MealSearchService searchService) : ControllerBase
{
    private const int MinQueryLength = 2;
    private const int MaxQueryLength = 100;

    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<MealResponse>>> Search(
        [FromQuery] string? q,
        CancellationToken cancellationToken)
    {
        var text = q?.Trim() ?? "";

        if (text.Length < MinQueryLength)
        {
            return BadRequest(new ErrorResponse(
                ErrorCodes.QueryTooShort,
                $"Enter at least {MinQueryLength} characters to search."));
        }

        if (text.Length > MaxQueryLength)
        {
            return BadRequest(new ErrorResponse(
                ErrorCodes.InvalidRequest,
                $"The search text can be at most {MaxQueryLength} characters."));
        }

        var results = await searchService.SearchAsync(text, cancellationToken);
        return Ok(results.Select(MealResponse.From).ToList());
    }
}
