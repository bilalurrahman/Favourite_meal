using System.Net;
using System.Text;
using System.Text.Json;
using FavoriteMeals.Api.Domain;
using FavoriteMeals.Api.MealDb;
using FavoriteMeals.Api.Tests.Infrastructure;

namespace FavoriteMeals.Api.Tests.Api;

public class ViewRemoveFavoritesTests
{
    private const string FavoritesUrl = "/api/favorites";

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

    private static readonly MealSummary Stew = new("53000", "Mystery Stew", "Beef", null, null);

    private static FavoriteRow Row(MealSummary meal, string addedAtUtc) => new()
    {
        MealId = meal.MealId,
        Name = meal.Name,
        Category = meal.Category,
        Area = meal.Area,
        ThumbnailUrl = meal.ThumbnailUrl,
        AddedAtUtc = addedAtUtc,
    };

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, string mealId) =>
        client.PostAsync(
            FavoritesUrl,
            new StringContent(JsonSerializer.Serialize(new { mealId }), Encoding.UTF8, "application/json"));

    private static (string?, string?, string?, string?, string?, string?) Fields(JsonElement favorite) =>
        (favorite.GetProperty("mealId").GetString(),
         favorite.GetProperty("name").GetString(),
         favorite.GetProperty("category").GetString(),
         favorite.GetProperty("area").GetString(),
         favorite.GetProperty("thumbnailUrl").GetString(),
         favorite.GetProperty("addedAtUtc").GetString());

    [Fact]
    public async Task US03_1_List_ReturnsEveryFavoriteNewestFirst()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        foreach (var meal in new[] { Salmon, Casserole, Stew })
        {
            factory.MealDb.LookupResult = meal;
            var added = await AddAsync(client, meal.MealId);
            Assert.Equal(HttpStatusCode.Created, added.StatusCode);
            factory.Time.UtcNow += TimeSpan.FromMinutes(1);
        }

        var response = await client.GetAsync(FavoritesUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var favorites = await JsonShape.ReadArrayAsync(response);
        Assert.All(favorites, JsonShape.AssertFavorite);
        Assert.Equal(
            [
                ("53000", "Mystery Stew", "Beef", null, null, "2026-12-07T10:02:00.123Z"),
                (Casserole.MealId, Casserole.Name, Casserole.Category, Casserole.Area, Casserole.ThumbnailUrl,
                 "2026-12-07T10:01:00.123Z"),
                (Salmon.MealId, Salmon.Name, Salmon.Category, Salmon.Area, Salmon.ThumbnailUrl,
                 "2026-12-07T10:00:00.123Z"),
            ],
            favorites.Select(Fields));
    }

    [Fact]
    public async Task US03_1_List_SameAddedTime_LaterAddComesFirst()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.Database.InsertFavoriteAsync(Row(Salmon, "2026-12-07T10:00:00.000Z"));
        await factory.Database.InsertFavoriteAsync(Row(Casserole, "2026-12-07T10:00:00.000Z"));

        var response = await client.GetAsync(FavoritesUrl);

        var favorites = await JsonShape.ReadArrayAsync(response);
        Assert.Equal(
            [Casserole.MealId, Salmon.MealId],
            favorites.Select(f => f.GetProperty("mealId").GetString()));
    }

    [Fact]
    public async Task US03_2_List_NoFavorites_Returns200EmptyArray()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(FavoritesUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Empty(await JsonShape.ReadArrayAsync(response));
    }

    [Fact]
    public async Task US03_3_Delete_Returns204WithEmptyBody_AndRemovesTheRow()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var salmonRow = Row(Salmon, "2026-12-07T10:00:00.000Z");
        await factory.Database.InsertFavoriteAsync(salmonRow);
        await factory.Database.InsertFavoriteAsync(Row(Casserole, "2026-12-07T10:01:00.000Z"));

        var response = await client.DeleteAsync($"{FavoritesUrl}/{Casserole.MealId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        Assert.Equal([salmonRow], await factory.Database.GetFavoritesAsync());
    }

    [Theory]
    [InlineData("52772")] // a real meal that was never saved
    [InlineData("abc")]
    public async Task US03_4_Delete_NotAFavorite_Returns404FavoriteNotFound(string mealId)
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var salmonRow = Row(Salmon, "2026-12-07T10:00:00.000Z");
        await factory.Database.InsertFavoriteAsync(salmonRow);

        var response = await client.DeleteAsync($"{FavoritesUrl}/{Uri.EscapeDataString(mealId)}");

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.NotFound, "FAVORITE_NOT_FOUND");
        Assert.Equal([salmonRow], await factory.Database.GetFavoritesAsync());
    }

    [Fact]
    public async Task US03_4_Delete_Twice_SecondReturns404FavoriteNotFound()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.Database.InsertFavoriteAsync(Row(Salmon, "2026-12-07T10:00:00.000Z"));

        var first = await client.DeleteAsync($"{FavoritesUrl}/{Salmon.MealId}");
        var second = await client.DeleteAsync($"{FavoritesUrl}/{Salmon.MealId}");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        await JsonShape.AssertErrorAsync(second, HttpStatusCode.NotFound, "FAVORITE_NOT_FOUND");
    }

    [Fact]
    public async Task US03_5_TheMealDbUnavailable_ListAndDeleteStillWork()
    {
        await using var factory = new ApiFactory();
        var down = new MealDbUnavailableException("TheMealDB could not be reached.");
        factory.MealDb.SearchException = down;
        factory.MealDb.LookupException = down;
        using var client = factory.CreateClient();
        await factory.Database.InsertFavoriteAsync(Row(Salmon, "2026-12-07T10:00:00.000Z"));
        await factory.Database.InsertFavoriteAsync(Row(Casserole, "2026-12-07T10:01:00.000Z"));

        var list = await client.GetAsync(FavoritesUrl);
        var delete = await client.DeleteAsync($"{FavoritesUrl}/{Salmon.MealId}");

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(
            [Casserole.MealId, Salmon.MealId],
            (await JsonShape.ReadArrayAsync(list)).Select(f => f.GetProperty("mealId").GetString()));
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Empty(factory.MealDb.Searches);
        Assert.Empty(factory.MealDb.Lookups);
    }

    [Fact]
    public async Task Section4_List_UnhandledError_Returns500InternalError()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.Database.InsertFavoriteAsync(Row(Salmon, "not a time"));

        var response = await client.GetAsync(FavoritesUrl);

        await JsonShape.AssertErrorAsync(response, HttpStatusCode.InternalServerError, "INTERNAL_ERROR");
    }
}
