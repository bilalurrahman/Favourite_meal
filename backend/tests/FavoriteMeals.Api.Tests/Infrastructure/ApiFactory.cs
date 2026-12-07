using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace FavoriteMeals.Api.Tests.Infrastructure;

/// <summary>
/// Hosts the API in memory against its own temporary SQLite file.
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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Favorites", ConnectionString);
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
