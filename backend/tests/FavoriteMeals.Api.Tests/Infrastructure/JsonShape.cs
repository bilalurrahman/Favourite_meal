using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace FavoriteMeals.Api.Tests.Infrastructure;

/// <summary>
/// Checks API responses as raw JSON, so the contract in spec section 4 is tested
/// independently of the C# types that produce it.
/// </summary>
public static partial class JsonShape
{
    private static readonly string[] MealProperties =
        ["area", "category", "isFavorite", "mealId", "name", "thumbnailUrl"];

    private static readonly string[] FavoriteProperties =
        ["addedAtUtc", "area", "category", "mealId", "name", "thumbnailUrl"];

    private static readonly string[] ErrorProperties = ["code", "message"];

    /// <summary><c>yyyy-MM-ddTHH:mm:ss.fffZ</c>, from docs/plan.md.</summary>
    [GeneratedRegex("^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}\\.[0-9]{3}Z$")]
    private static partial Regex UtcTimestamp();

    public static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    public static async Task<IReadOnlyList<JsonElement>> ReadArrayAsync(HttpResponseMessage response)
    {
        var root = await ReadJsonAsync(response);
        Assert.Equal(JsonValueKind.Array, root.ValueKind);
        return [.. root.EnumerateArray()];
    }

    /// <summary>Exactly the six meal properties, in camelCase, with JSON types from the spec.</summary>
    public static void AssertMeal(JsonElement meal)
    {
        Assert.Equal(JsonValueKind.Object, meal.ValueKind);
        Assert.Equal(MealProperties, PropertyNames(meal));
        AssertKind(meal, "mealId", JsonValueKind.String);
        AssertKind(meal, "name", JsonValueKind.String);
        AssertKind(meal, "category", JsonValueKind.String, JsonValueKind.Null);
        AssertKind(meal, "area", JsonValueKind.String, JsonValueKind.Null);
        AssertKind(meal, "thumbnailUrl", JsonValueKind.String, JsonValueKind.Null);
        AssertKind(meal, "isFavorite", JsonValueKind.True, JsonValueKind.False);
    }

    /// <summary>
    /// Exactly the six favorite properties (the meal without <c>isFavorite</c>, plus
    /// <c>addedAtUtc</c>), in camelCase, with <c>addedAtUtc</c> as <c>yyyy-MM-ddTHH:mm:ss.fffZ</c>.
    /// </summary>
    public static void AssertFavorite(JsonElement favorite)
    {
        Assert.Equal(JsonValueKind.Object, favorite.ValueKind);
        Assert.Equal(FavoriteProperties, PropertyNames(favorite));
        AssertKind(favorite, "mealId", JsonValueKind.String);
        AssertKind(favorite, "name", JsonValueKind.String);
        AssertKind(favorite, "category", JsonValueKind.String, JsonValueKind.Null);
        AssertKind(favorite, "area", JsonValueKind.String, JsonValueKind.Null);
        AssertKind(favorite, "thumbnailUrl", JsonValueKind.String, JsonValueKind.Null);
        AssertKind(favorite, "addedAtUtc", JsonValueKind.String);
        Assert.Matches(UtcTimestamp(), favorite.GetProperty("addedAtUtc").GetString());
    }

    /// <summary>The status, a JSON content type, and a body of exactly <c>{ code, message }</c>.</summary>
    public static async Task AssertErrorAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var error = await ReadJsonAsync(response);
        Assert.Equal(JsonValueKind.Object, error.ValueKind);
        Assert.Equal(ErrorProperties, PropertyNames(error));
        AssertKind(error, "code", JsonValueKind.String);
        AssertKind(error, "message", JsonValueKind.String);
        Assert.Equal(expectedCode, error.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
    }

    private static string[] PropertyNames(JsonElement element) =>
        [.. element.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)];

    private static void AssertKind(JsonElement element, string property, params JsonValueKind[] allowed) =>
        Assert.Contains(element.GetProperty(property).ValueKind, allowed);
}
