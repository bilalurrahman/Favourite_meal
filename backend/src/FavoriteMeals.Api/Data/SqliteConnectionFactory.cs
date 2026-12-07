using Microsoft.Data.Sqlite;

namespace FavoriteMeals.Api.Data;

/// <summary>
/// Opens a new SQLite connection per call. The connection string's data source is
/// already resolved to an absolute path (see <see cref="DatabaseInitializer.ResolveConnectionString"/>).
/// </summary>
public sealed class SqliteConnectionFactory(string connectionString)
{
    public string ConnectionString { get; } = connectionString;

    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
