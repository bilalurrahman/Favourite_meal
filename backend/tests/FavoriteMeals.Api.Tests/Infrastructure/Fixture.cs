namespace FavoriteMeals.Api.Tests.Infrastructure;

/// <summary>
/// Reads the TheMealDB responses saved under <c>Fixtures/</c> (captured 2026-12-07, trimmed).
/// </summary>
public static class Fixture
{
    public static string Read(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName));
}
