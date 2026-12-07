using System.Collections.Concurrent;
using FavoriteMeals.Api.Domain;
using FavoriteMeals.Api.MealDb;

namespace FavoriteMeals.Api.Tests.Infrastructure;

/// <summary>
/// Replaces TheMealDB in API tests. Set what it returns or throws, and read what it was asked.
/// </summary>
public sealed class FakeMealDbClient : IMealDbClient
{
    private readonly ConcurrentQueue<string> _searches = new();

    public IReadOnlyList<MealSummary> SearchResults { get; set; } = [];

    public Exception? SearchException { get; set; }

    /// <summary>The text of every search the API sent, in order.</summary>
    public IReadOnlyList<string> Searches => [.. _searches];

    public Task<IReadOnlyList<MealSummary>> SearchByNameAsync(string text, CancellationToken cancellationToken)
    {
        _searches.Enqueue(text);
        return SearchException is null
            ? Task.FromResult(SearchResults)
            : Task.FromException<IReadOnlyList<MealSummary>>(SearchException);
    }
}
