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
/// <see cref="FakeMealDbClient"/> in place of TheMealDB.
/// The file is deleted when the factory is disposed.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private bool _databaseDeleted;

    public string DatabasePath { get; } =
        Path.Combine(Path.GetTempPath(), $"favorite-meals-tests-{Guid.NewGuid():N}.db");

    public string ConnectionString =>
        new SqliteConnectionStringBuilder { DataSource = DatabasePath }.ToString();

    public TestDatabase Database => new(ConnectionString);

    public FakeMealDbClient MealDb { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Favorites", ConnectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMealDbClient>();
            services.AddSingleton<IMealDbClient>(MealDb);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && !_databaseDeleted)
        {
            _databaseDeleted = true;

            // Pooled connections keep the file locked on Windows.
            SqliteConnection.ClearAllPools();
            File.Delete(DatabasePath);
        }
    }
}
