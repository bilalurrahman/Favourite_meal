using FavoriteMeals.Api.MealDb;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FavoriteMeals.Api.Tests.Infrastructure;

/// <summary>
/// Hosts the API in memory against its own temporary SQLite file, with
/// <see cref="FakeMealDbClient"/> in place of TheMealDB and <see cref="FixedTimeProvider"/>
/// as the clock. The file is deleted when the factory is disposed, unless
/// <see cref="KeepDatabaseOnDispose"/> is set.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    /// <summary>The time every test starts at, unless it moves <see cref="Time"/>.</summary>
    public static readonly DateTimeOffset StartTime = new(2026, 12, 7, 10, 0, 0, 123, TimeSpan.Zero);

    private bool _databaseDeleted;

    /// <summary>Set it to reuse the file of an earlier factory, as a restarted backend would.</summary>
    public string DatabasePath { get; init; } =
        Path.Combine(Path.GetTempPath(), $"favorite-meals-tests-{Guid.NewGuid():N}.db");

    /// <summary>Leaves the file in place on dispose, so another factory can open it.</summary>
    public bool KeepDatabaseOnDispose { get; init; }

    public string ConnectionString =>
        new SqliteConnectionStringBuilder { DataSource = DatabasePath }.ToString();

    public TestDatabase Database => new(ConnectionString);

    public FakeMealDbClient MealDb { get; } = new();

    public FixedTimeProvider Time { get; } = new(StartTime);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Favorites", ConnectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMealDbClient>();
            services.AddSingleton<IMealDbClient>(MealDb);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && !KeepDatabaseOnDispose && !_databaseDeleted)
        {
            _databaseDeleted = true;

            // Pooled connections keep the file locked on Windows.
            SqliteConnection.ClearAllPools();
            File.Delete(DatabasePath);
        }
    }
}
