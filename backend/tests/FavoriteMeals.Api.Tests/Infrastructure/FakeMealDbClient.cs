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
    private readonly ConcurrentQueue<string> _lookups = new();

    public IReadOnlyList<MealSummary> SearchResults { get; set; } = [];

    public Exception? SearchException { get; set; }

    /// <summary>What every lookup returns, whatever id it is given. Null means not found.</summary>
    public MealSummary? LookupResult { get; set; }

    public Exception? LookupException { get; set; }

    /// <summary>The text of every search the API sent, in order.</summary>
    public IReadOnlyList<string> Searches => [.. _searches];

    /// <summary>The id of every lookup the API sent, in order.</summary>
    public IReadOnlyList<string> Lookups => [.. _lookups];

    public Task<IReadOnlyList<MealSummary>> SearchByNameAsync(string text, CancellationToken cancellationToken)
    {
        _searches.Enqueue(text);
        return SearchException is null
            ? Task.FromResult(SearchResults)
            : Task.FromException<IReadOnlyList<MealSummary>>(SearchException);
    }

    public Task<MealSummary?> LookupByIdAsync(string mealId, CancellationToken cancellationToken)
    {
        _lookups.Enqueue(mealId);
        return LookupException is null
            ? Task.FromResult(LookupResult)
            : Task.FromException<MealSummary?>(LookupException);
    }
}
