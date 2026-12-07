using System.Text.Json;
using FavoriteMeals.Api.Domain;

namespace FavoriteMeals.Api.MealDb;

/// <summary>
/// Typed <see cref="HttpClient"/> for TheMealDB. No retries.
/// </summary>
public sealed class MealDbClient(HttpClient httpClient) : IMealDbClient
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public async Task<IReadOnlyList<MealSummary>> SearchByNameAsync(
        string text,
        CancellationToken cancellationToken)
    {
        using var document = await GetJsonAsync(
            $"search.php?s={Uri.EscapeDataString(text)}",
            cancellationToken);

        var meals = GetMeals(document);
        return meals.ValueKind switch
        {
            JsonValueKind.Null => [],
            JsonValueKind.Array => meals.EnumerateArray().Select(ReadMeal).ToList(),
            _ => throw Unreadable("'meals' is neither an array nor null."),
        };
    }

    public async Task<MealSummary?> LookupByIdAsync(string mealId, CancellationToken cancellationToken)
    {
        using var document = await GetJsonAsync(
            $"lookup.php?i={Uri.EscapeDataString(mealId)}",
            cancellationToken);

        var meals = GetMeals(document);
        return meals.ValueKind switch
        {
            JsonValueKind.Null => null,
            // TheMealDB's answer to a blank or non-numeric id (spec section 3).
            JsonValueKind.String when meals.ValueEquals(InvalidIdAnswer) => null,
            JsonValueKind.Array => meals.EnumerateArray().Select(ReadMeal).FirstOrDefault(),
            _ => throw Unreadable("'meals' is neither an array, null nor \"Invalid ID\"."),
        };
    }

    private const string InvalidIdAnswer = "Invalid ID";

    private async Task<JsonDocument> GetJsonAsync(string requestUri, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(requestUri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new MealDbUnavailableException(
                    $"TheMealDB returned HTTP {(int)response.StatusCode}.");
            }

            await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            // The caller did not cancel, so HttpClient's timeout fired.
            throw new MealDbUnavailableException("TheMealDB did not answer in time.", exception);
        }
        catch (HttpRequestException exception)
        {
            throw new MealDbUnavailableException("TheMealDB could not be reached.", exception);
        }
        catch (JsonException exception)
        {
            throw new MealDbUnavailableException("TheMealDB returned unreadable JSON.", exception);
        }
    }

    private static JsonElement GetMeals(JsonDocument document)
    {
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("meals", out var meals))
        {
            throw Unreadable("The response has no 'meals' property.");
        }

        return meals;
    }

    private static MealSummary ReadMeal(JsonElement meal)
    {
        if (meal.ValueKind != JsonValueKind.Object)
        {
            throw Unreadable("A meal is not a JSON object.");
        }

        var mealId = ReadText(meal, "idMeal") ?? throw Unreadable("A meal has no 'idMeal'.");
        var name = ReadText(meal, "strMeal") ?? throw Unreadable("A meal has no 'strMeal'.");

        return new MealSummary(
            mealId,
            name,
            ReadText(meal, "strCategory"),
            ReadText(meal, "strArea"),
            ReadText(meal, "strMealThumb"));
    }

    /// <summary>Returns the string value, or null when it is missing, not a string, or blank.</summary>
    private static string? ReadText(JsonElement meal, string propertyName) =>
        meal.TryGetProperty(propertyName, out var value)
        && value.ValueKind == JsonValueKind.String
        && value.GetString() is { } text
        && !string.IsNullOrWhiteSpace(text)
            ? text
            : null;

    private static MealDbUnavailableException Unreadable(string detail) =>
        new($"TheMealDB returned an unexpected response: {detail}");
}
