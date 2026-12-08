using System.Net;
using System.Text;
using System.Text.Json;
using FavoriteMeals.Api.Domain;
using FavoriteMeals.Api.MealDb;
using FavoriteMeals.Api.Tests.Infrastructure;

namespace FavoriteMeals.Api.Tests.Api;

public class AddFavoriteTests
{
    private const string FavoritesUrl = "/api/favorites";

    /// <summary><see cref="ApiFactory.StartTime"/> as the API writes it.</summary>
    private const string StartTimeText = "2026-12-07T10:00:00.123Z";

    private static readonly MealSummary Casserole = new(
        "52772",
        "Teriyaki Chicken Casserole",
        "Chicken",
        "Japanese",
        "https://www.themealdb.com/images/media/meals/wvpsxx1468256321.jpg");

    private static readonly FavoriteRow CasseroleRow = new()
    {
        MealId = Casserole.MealId,
        Name = Casserole.Name,
        Category = Casserole.Category,
        Area = Casserole.Area,
        ThumbnailUrl = Casserole.ThumbnailUrl,
        AddedAtUtc = StartTimeText,
    };

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static Task<HttpResponseMessage> PostMealIdAsync(HttpClient client, string mealId) =>
        client.PostAsync(FavoritesUrl, Json(JsonSerializer.Serialize(new { mealId })));

    private static (string?, string?, string?, string?, string?, string?) Fields(JsonElement favorite) =>
        (favorite.GetProperty("mealId").GetString(),
         favorite.GetProperty("name").GetString(),
         favorite.GetProperty("category").GetString(),
         favorite.GetProperty("area").GetString(),
         favorite.GetProperty("thumbnailUrl").GetString(),
         favorite.GetProperty("addedAtUtc").GetString());

    [Fact]
    public async Task US02_1_Add_Returns201WithTheFavoriteAndStoresIt()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupResult = Casserole;
        using var client = factory.CreateClient();

        var response = await PostMealIdAsync(client, "52772");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Null(response.Headers.Location);
        var favorite = await JsonShape.ReadJsonAsync(response);
        JsonShape.AssertFavorite(favorite);
        Assert.Equal(
            (Casserole.MealId, Casserole.Name, Casserole.Category, Casserole.Area, Casserole.ThumbnailUrl,
             StartTimeText),
            Fields(favorite));
        Assert.Equal([CasseroleRow], await factory.Database.GetFavoritesAsync());
        Assert.Equal(["52772"], factory.MealDb.Lookups);
    }

    [Fact]
    public async Task US02_1_Add_StoresTheLookupData_NotNameOrPictureFromTheRequest()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupResult = Casserole;
        using var client = factory.CreateClient();

        var response = await client.PostAsync(FavoritesUrl, Json(
            """
            {
              "mealId": "52772",
              "name": "Something else",
              "category": "Made up",
              "area": "Nowhere",
              "thumbnailUrl": "https://example.com/other.jpg"
            }
            """));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var favorite = await JsonShape.ReadJsonAsync(response);
        Assert.Equal(Casserole.Name, favorite.GetProperty("name").GetString());
        Assert.Equal(Casserole.ThumbnailUrl, favorite.GetProperty("thumbnailUrl").GetString());
        Assert.Equal([CasseroleRow], await factory.Database.GetFavoritesAsync());
    }

    [Fact]
    public async Task US02_2_Add_AlreadyFavorite_Returns409WithoutCallingTheMealDb()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupResult = Casserole;
        using var client = factory.CreateClient();
        var saved = CasseroleRow with { AddedAtUtc = "2026-12-01T08:00:00.000Z" };
        await factory.Database.InsertFavoriteAsync(saved);

        var response = await PostMealIdAsync(client, "52772");

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.Conflict, "ALREADY_FAVORITE");
        Assert.Equal([saved], await factory.Database.GetFavoritesAsync());
        Assert.Empty(factory.MealDb.Lookups);
    }

    [Fact]
    public async Task US02_2_Add_LeadingZeroIdOfAFavorite_Returns409AndKeepsOneRow()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupResult = Casserole; // TheMealDB answers 052772 with idMeal 52772
        using var client = factory.CreateClient();

        var first = await PostMealIdAsync(client, "52772");
        var second = await PostMealIdAsync(client, "052772");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        await JsonShape.AssertErrorAsync(second, HttpStatusCode.Conflict, "ALREADY_FAVORITE");
        Assert.Equal([CasseroleRow], await factory.Database.GetFavoritesAsync());
        Assert.Equal(["52772", "052772"], factory.MealDb.Lookups);
    }

    [Fact]
    public async Task US02_3_Add_MealUnknownToTheMealDb_Returns404AndStoresNothing()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupResult = null;
        using var client = factory.CreateClient();

        var response = await PostMealIdAsync(client, "99999999");

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.NotFound, "MEAL_NOT_FOUND");
        Assert.Empty(await factory.Database.GetFavoritesAsync());
        Assert.Equal(["99999999"], factory.MealDb.Lookups);
    }

    [Fact]
    public async Task US02_4_Add_TheMealDbFails_Returns502AndStoresNothing()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupException = new MealDbUnavailableException("TheMealDB did not answer in time.");
        using var client = factory.CreateClient();

        var response = await PostMealIdAsync(client, "52772");

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.BadGateway, "UPSTREAM_UNAVAILABLE");
        Assert.Empty(await factory.Database.GetFavoritesAsync());
    }

    [Theory]
    [InlineData(null)] // no body at all
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{ "mealId": null }""")]
    [InlineData("""{ "mealId": 52772 }""")]
    public async Task Section4_Add_MissingOrMalformedBody_Returns400InvalidRequest(string? body)
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupResult = Casserole;
        using var client = factory.CreateClient();

        var response = await client.PostAsync(FavoritesUrl, body is null ? null : Json(body));

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.BadRequest, "INVALID_REQUEST");
        Assert.Empty(factory.MealDb.Lookups);
        Assert.Empty(await factory.Database.GetFavoritesAsync());
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/x-www-form-urlencoded")]
    [InlineData("application/xml")]
    public async Task Section4_Add_BodyThatIsNotJson_Returns400InvalidRequest(string contentType)
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupResult = Casserole;
        using var client = factory.CreateClient();

        var response = await client.PostAsync(
            FavoritesUrl,
            new StringContent("""{ "mealId": "52772" }""", Encoding.UTF8, contentType));

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.BadRequest, "INVALID_REQUEST");
        Assert.Empty(factory.MealDb.Lookups);
        Assert.Empty(await factory.Database.GetFavoritesAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("52a72")]
    [InlineData("-1")]
    [InlineData("527.72")]
    [InlineData(" 52772")]
    [InlineData("52772 ")]
    [InlineData("٥٢٧٧٢")] // Arabic-Indic digits are digits, but not 0-9
    public async Task Section4_Add_BlankOrNonNumericMealId_Returns400InvalidRequest(string mealId)
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupResult = Casserole;
        using var client = factory.CreateClient();

        var response = await PostMealIdAsync(client, mealId);

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.BadRequest, "INVALID_REQUEST");
        Assert.Empty(factory.MealDb.Lookups);
        Assert.Empty(await factory.Database.GetFavoritesAsync());
    }

    [Fact]
    public async Task Section4_Add_MealIdOf11Digits_Returns400InvalidRequest()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupResult = Casserole;
        using var client = factory.CreateClient();

        var response = await PostMealIdAsync(client, "12345678901");

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.BadRequest, "INVALID_REQUEST");
        Assert.Empty(factory.MealDb.Lookups);
        Assert.Empty(await factory.Database.GetFavoritesAsync());
    }

    [Fact]
    public async Task Section4_Add_MealIdOf10Digits_ReachesTheLookup()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupResult = null;
        using var client = factory.CreateClient();

        var response = await PostMealIdAsync(client, "1234567890");

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.NotFound, "MEAL_NOT_FOUND");
        Assert.Equal(["1234567890"], factory.MealDb.Lookups);
    }

    [Fact]
    public async Task Section4_Add_UnhandledError_Returns500InternalError()
    {
        await using var factory = new ApiFactory();
        factory.MealDb.LookupException = new InvalidOperationException("Something nobody expected.");
        using var client = factory.CreateClient();

        var response = await PostMealIdAsync(client, "52772");

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.InternalServerError, "INTERNAL_ERROR");
        Assert.Empty(await factory.Database.GetFavoritesAsync());
    }

    [Fact]
    public async Task US02_5_Add_FavoriteSurvivesABackendRestart()
    {
        string databasePath;
        await using (var first = new ApiFactory { KeepDatabaseOnDispose = true })
        {
            databasePath = first.DatabasePath;
            first.MealDb.LookupResult = Casserole;
            using var client = first.CreateClient();

            var added = await PostMealIdAsync(client, "52772");

            Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        }

        await using var second = new ApiFactory { DatabasePath = databasePath };
        second.MealDb.SearchResults = [Casserole];
        using var restartedClient = second.CreateClient();

        Assert.Equal([CasseroleRow], await second.Database.GetFavoritesAsync());
        var search = await restartedClient.GetAsync("/api/meals/search?q=teriyaki");
        var meal = Assert.Single(await JsonShape.ReadArrayAsync(search));
        Assert.True(meal.GetProperty("isFavorite").GetBoolean());
    }
}
