using System.Net;
using System.Text.Json;
using FavoriteMeals.Api.Domain;
using FavoriteMeals.Api.Errors;
using FavoriteMeals.Api.MealDb;
using FavoriteMeals.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace FavoriteMeals.Api.Tests.Api;

public class SearchMealsTests
{
    private static readonly MealSummary Salmon = new(
        "52773",
        "Honey Teriyaki Salmon",
        "Seafood",
        "Japanese",
        "https://www.themealdb.com/images/media/meals/xxyupu1468262513.jpg");

    private static readonly MealSummary Casserole = new(
        "52772",
        "Teriyaki Chicken Casserole",
        "Chicken",
        "Japanese",
        "https://www.themealdb.com/images/media/meals/wvpsxx1468256321.jpg");

    private static readonly MealSummary NoAreaOrPicture = new("53000", "Mystery Stew", "Beef", null, null);

    private static string SearchUrl(string? q) =>
        q is null ? "/api/meals/search" : $"/api/meals/search?q={Uri.EscapeDataString(q)}";

    private static (string?, string?, string?, string?, string?, bool) Fields(JsonElement meal) =>
        (meal.GetProperty("mealId").GetString(),
         meal.GetProperty("name").GetString(),
         meal.GetProperty("category").GetString(),
         meal.GetProperty("area").GetString(),
         meal.GetProperty("thumbnailUrl").GetString(),
         meal.GetProperty("isFavorite").GetBoolean());

    [Fact]
    public async Task US01_1_Search_Returns200WithMealsInUpstreamOrder()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.SearchResults = [Salmon, Casserole, NoAreaOrPicture];
        using var client = factory.CreateClient();

        var response = await client.GetAsync(SearchUrl("teriyaki"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var meals = await JsonShape.ReadArrayAsync(response);
        Assert.All(meals, JsonShape.AssertMeal);
        Assert.Equal(
            [
                (Salmon.MealId, Salmon.Name, Salmon.Category, Salmon.Area, Salmon.ThumbnailUrl, false),
                (Casserole.MealId, Casserole.Name, Casserole.Category, Casserole.Area, Casserole.ThumbnailUrl, false),
                ("53000", "Mystery Stew", "Beef", null, null, false),
            ],
            meals.Select(Fields));
        Assert.Equal(["teriyaki"], factory.MealDb.Searches);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a")]
    [InlineData(" a ")]
    public async Task US01_2_Search_QueryUnder2TrimmedChars_Returns400QueryTooShort(string? q)
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(SearchUrl(q));

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.BadRequest, "QUERY_TOO_SHORT");
        Assert.Empty(factory.MealDb.Searches);
    }

    [Fact]
    public async Task US01_2_Search_Query2TrimmedChars_SearchesWithTrimmedText()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(SearchUrl("  ab  "));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["ab"], factory.MealDb.Searches);
    }

    [Fact]
    public async Task Section4_Search_QueryOver100TrimmedChars_Returns400InvalidRequest()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(SearchUrl(" " + new string('a', 101) + " "));

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.BadRequest, "INVALID_REQUEST");
        Assert.Empty(factory.MealDb.Searches);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Section4_Search_Query100TrimmedChars_Returns200WithTrimmedText(string padding)
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var text = new string('a', 100);

        var response = await client.GetAsync(SearchUrl(padding + text + padding));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([text], factory.MealDb.Searches);
    }

    [Fact]
    public async Task US01_3_Search_NoMatches_Returns200EmptyArray()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.SearchResults = [];
        using var client = factory.CreateClient();

        var response = await client.GetAsync(SearchUrl("zzqqxx"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await JsonShape.ReadArrayAsync(response));
    }

    [Fact]
    public async Task US01_4_Search_UpstreamUnavailable_Returns502UpstreamUnavailable()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.SearchException = new MealDbUnavailableException("TheMealDB did not answer in time.");
        using var client = factory.CreateClient();

        var response = await client.GetAsync(SearchUrl("teriyaki"));

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.BadGateway, "UPSTREAM_UNAVAILABLE");
    }

    [Fact]
    public async Task Section4_Search_UnhandledError_Returns500InternalError()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.SearchException = new InvalidOperationException("Something nobody expected.");
        using var client = factory.CreateClient();

        var response = await client.GetAsync(SearchUrl("teriyaki"));

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.InternalServerError, "INTERNAL_ERROR");
    }

    [Theory]
    [InlineData(typeof(OperationCanceledException))]
    [InlineData(typeof(MealDbUnavailableException))]
    [InlineData(typeof(InvalidOperationException))]
    public async Task Plan_ExceptionHandler_RequestAborted_WritesNothing(Type exceptionType)
    {
        var handler = new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance);
        using var aborted = new CancellationTokenSource();
        await aborted.CancelAsync();
        var context = new DefaultHttpContext { RequestAborted = aborted.Token };
        context.Response.Body = new MemoryStream();
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Request aborted.")!;

        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Theory]
    [InlineData(typeof(OperationCanceledException), null)]
    [InlineData(typeof(MealDbUnavailableException), LogLevel.Warning)]
    [InlineData(typeof(InvalidOperationException), LogLevel.Error)]
    public async Task Plan_ExceptionHandler_RequestAborted_StillLogsARealError(
        Type exceptionType,
        LogLevel? expectedLevel)
    {
        var logger = new RecordingLogger<ApiExceptionHandler>();
        var handler = new ApiExceptionHandler(logger);
        using var aborted = new CancellationTokenSource();
        await aborted.CancelAsync();
        var context = new DefaultHttpContext { RequestAborted = aborted.Token };
        context.Response.Body = new MemoryStream();
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Something failed.")!;

        await handler.TryHandleAsync(context, exception, CancellationToken.None);

        if (expectedLevel is null)
        {
            Assert.Empty(logger.Entries);
        }
        else
        {
            var entry = Assert.Single(logger.Entries);
            Assert.Equal(expectedLevel, entry.Level);
            Assert.Same(exception, entry.Exception);
        }
    }

    [Fact]
    public async Task US01_5_Search_MealInFavorites_IsMarkedFavorite()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.SearchResults = [Salmon, Casserole, NoAreaOrPicture];
        using var client = factory.CreateClient();
        await factory.Database.InsertFavoriteAsync(new FavoriteRow
        {
            MealId = Casserole.MealId,
            Name = Casserole.Name,
            Category = Casserole.Category,
            Area = Casserole.Area,
            ThumbnailUrl = Casserole.ThumbnailUrl,
            AddedAtUtc = "2026-12-07T10:00:00.000Z",
        });

        var response = await client.GetAsync(SearchUrl("teriyaki"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var meals = await JsonShape.ReadArrayAsync(response);
        Assert.All(meals, JsonShape.AssertMeal);
        Assert.Equal(
            [("52773", false), ("52772", true), ("53000", false)],
            meals.Select(m => (m.GetProperty("mealId").GetString(), m.GetProperty("isFavorite").GetBoolean())));
    }
}
