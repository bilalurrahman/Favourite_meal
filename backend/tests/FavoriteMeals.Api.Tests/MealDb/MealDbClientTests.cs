using System.Net;
using FavoriteMeals.Api.Domain;
using FavoriteMeals.Api.MealDb;
using FavoriteMeals.Api.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace FavoriteMeals.Api.Tests.MealDb;

public class MealDbClientTests
{
    private const string BaseUrl = "https://www.themealdb.com/api/json/v1/1/";

    private static MealDbClient CreateClient(StubHttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri(BaseUrl) });

    [Fact]
    public async Task US01_1_Search_MapsTheMealFields()
    {
        var client = CreateClient(StubHttpMessageHandler.Returning(Fixture.Read("search-hit.json")));

        var meals = await client.SearchByNameAsync("teriyaki", CancellationToken.None);

        Assert.Equal(
            [
                new MealSummary(
                    "52773",
                    "Honey Teriyaki Salmon",
                    "Seafood",
                    "Japanese",
                    "https://www.themealdb.com/images/media/meals/xxyupu1468262513.jpg"),
                new MealSummary(
                    "52772",
                    "Teriyaki Chicken Casserole",
                    "Chicken",
                    "Japanese",
                    "https://www.themealdb.com/images/media/meals/wvpsxx1468256321.jpg"),
            ],
            meals);
    }

    [Fact]
    public async Task US01_1_Search_UrlEncodesTheQuery()
    {
        var handler = StubHttpMessageHandler.Returning(Fixture.Read("search-no-results.json"));
        var client = CreateClient(handler);

        await client.SearchByNameAsync("mac & cheese", CancellationToken.None);

        var uri = Assert.Single(handler.RequestedUris);
        Assert.Equal($"{BaseUrl}search.php?s=mac%20%26%20cheese", uri.AbsoluteUri);
    }

    [Fact]
    public async Task US01_1_Search_BlankOptionalValues_BecomeNull()
    {
        const string body =
            """
            { "meals": [ { "idMeal": "1", "strMeal": "Plain", "strCategory": "", "strArea": "  ", "strMealThumb": null } ] }
            """;
        var client = CreateClient(StubHttpMessageHandler.Returning(body));

        var meals = await client.SearchByNameAsync("plain", CancellationToken.None);

        Assert.Equal([new MealSummary("1", "Plain", null, null, null)], meals);
    }

    [Fact]
    public async Task US01_3_Search_MealsNull_ReturnsEmptyList()
    {
        var client = CreateClient(StubHttpMessageHandler.Returning(Fixture.Read("search-no-results.json")));

        var meals = await client.SearchByNameAsync("zzqqxx", CancellationToken.None);

        Assert.Empty(meals);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task US01_4_Search_Non2xxStatus_ThrowsMealDbUnavailable(HttpStatusCode status)
    {
        var client = CreateClient(StubHttpMessageHandler.Returning("{}", status));

        await Assert.ThrowsAsync<MealDbUnavailableException>(
            () => client.SearchByNameAsync("teriyaki", CancellationToken.None));
    }

    [Fact]
    public async Task US01_4_Search_NetworkError_ThrowsMealDbUnavailable()
    {
        var client = CreateClient(StubHttpMessageHandler.Throwing(new HttpRequestException("No route to host")));

        await Assert.ThrowsAsync<MealDbUnavailableException>(
            () => client.SearchByNameAsync("teriyaki", CancellationToken.None));
    }

    [Theory]
    [InlineData("<html>not json</html>")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("""{ "meals": "unexpected" }""")]
    [InlineData("""{ "meals": [ { "strMeal": "No id" } ] }""")]
    public async Task US01_4_Search_UnreadableJson_ThrowsMealDbUnavailable(string body)
    {
        var client = CreateClient(StubHttpMessageHandler.Returning(body));

        await Assert.ThrowsAsync<MealDbUnavailableException>(
            () => client.SearchByNameAsync("teriyaki", CancellationToken.None));
    }

    [Fact]
    public async Task US01_4_Search_Timeout_ThrowsMealDbUnavailable()
    {
        // HttpClient reports a handler cancellation it did not ask for as a timeout,
        // the same way it reports its own Timeout firing. No real waiting happens here.
        var client = CreateClient(StubHttpMessageHandler.Throwing(new TaskCanceledException()));

        await Assert.ThrowsAsync<MealDbUnavailableException>(
            () => client.SearchByNameAsync("teriyaki", CancellationToken.None));
    }

    [Fact]
    public async Task US01_4_Search_CallerCanceled_ThrowsOperationCanceled()
    {
        var client = CreateClient(StubHttpMessageHandler.Returning(Fixture.Read("search-hit.json")));
        using var canceled = new CancellationTokenSource();
        await canceled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.SearchByNameAsync("teriyaki", canceled.Token));
    }

    [Fact]
    public async Task US01_4_RegisteredClient_HasFiveSecondTimeoutAndBaseUrl()
    {
        await using var factory = new ApiFactory();
        var httpClientFactory = factory.Services.GetRequiredService<IHttpClientFactory>();

        var httpClient = httpClientFactory.CreateClient(nameof(IMealDbClient));

        Assert.Equal(TimeSpan.FromSeconds(5), httpClient.Timeout);
        Assert.Equal(new Uri(BaseUrl), httpClient.BaseAddress);
    }

    [Fact]
    public async Task US02_1_Lookup_RequestsTheMealById()
    {
        var handler = StubHttpMessageHandler.Returning(Fixture.Read("lookup-hit.json"));
        var client = CreateClient(handler);

        await client.LookupByIdAsync("52772", CancellationToken.None);

        var uri = Assert.Single(handler.RequestedUris);
        Assert.Equal($"{BaseUrl}lookup.php?i=52772", uri.AbsoluteUri);
    }

    [Fact]
    public async Task US02_1_Lookup_Hit_ReturnsTheMealWithTheCanonicalId()
    {
        // The fixture is TheMealDB's answer to lookup.php?i=052772: it ignores the leading zero.
        var client = CreateClient(StubHttpMessageHandler.Returning(Fixture.Read("lookup-hit.json")));

        var meal = await client.LookupByIdAsync("052772", CancellationToken.None);

        Assert.Equal(
            new MealSummary(
                "52772",
                "Teriyaki Chicken Casserole",
                "Chicken",
                "Japanese",
                "https://www.themealdb.com/images/media/meals/wvpsxx1468256321.jpg"),
            meal);
    }

    [Theory]
    [InlineData("lookup-not-found.json")]
    [InlineData("lookup-invalid-id.json")]
    public async Task US02_3_Lookup_UnknownOrInvalidId_ReturnsNull(string fixtureName)
    {
        var client = CreateClient(StubHttpMessageHandler.Returning(Fixture.Read(fixtureName)));

        var meal = await client.LookupByIdAsync("99999999", CancellationToken.None);

        Assert.Null(meal);
    }

    [Fact]
    public async Task US02_3_Lookup_EmptyMealsArray_ReturnsNull()
    {
        var client = CreateClient(StubHttpMessageHandler.Returning("""{ "meals": [] }"""));

        var meal = await client.LookupByIdAsync("52772", CancellationToken.None);

        Assert.Null(meal);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task US02_4_Lookup_Non2xxStatus_ThrowsMealDbUnavailable(HttpStatusCode status)
    {
        var client = CreateClient(StubHttpMessageHandler.Returning("{}", status));

        await Assert.ThrowsAsync<MealDbUnavailableException>(
            () => client.LookupByIdAsync("52772", CancellationToken.None));
    }

    [Fact]
    public async Task US02_4_Lookup_NetworkError_ThrowsMealDbUnavailable()
    {
        var client = CreateClient(StubHttpMessageHandler.Throwing(new HttpRequestException("No route to host")));

        await Assert.ThrowsAsync<MealDbUnavailableException>(
            () => client.LookupByIdAsync("52772", CancellationToken.None));
    }

    [Fact]
    public async Task US02_4_Lookup_Timeout_ThrowsMealDbUnavailable()
    {
        var client = CreateClient(StubHttpMessageHandler.Throwing(new TaskCanceledException()));

        await Assert.ThrowsAsync<MealDbUnavailableException>(
            () => client.LookupByIdAsync("52772", CancellationToken.None));
    }

    [Theory]
    [InlineData("<html>not json</html>")]
    [InlineData("{}")]
    [InlineData("""{ "meals": "Something else" }""")]
    [InlineData("""{ "meals": 42 }""")]
    [InlineData("""{ "meals": [ { "strMeal": "No id" } ] }""")]
    public async Task US02_4_Lookup_UnreadableJson_ThrowsMealDbUnavailable(string body)
    {
        var client = CreateClient(StubHttpMessageHandler.Returning(body));

        await Assert.ThrowsAsync<MealDbUnavailableException>(
            () => client.LookupByIdAsync("52772", CancellationToken.None));
    }
}
