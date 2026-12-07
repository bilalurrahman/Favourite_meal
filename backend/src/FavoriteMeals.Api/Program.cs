using FavoriteMeals.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddSingleton(services =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var environment = services.GetRequiredService<IHostEnvironment>();
    var connectionString = configuration.GetConnectionString("Favorites")
        ?? throw new InvalidOperationException("Connection string 'Favorites' is not configured.");

    return new SqliteConnectionFactory(
        DatabaseInitializer.ResolveConnectionString(connectionString, environment.ContentRootPath));
});
builder.Services.AddSingleton<DatabaseInitializer>();

var app = builder.Build();

await app.Services.GetRequiredService<DatabaseInitializer>()
    .InitializeAsync(app.Lifetime.ApplicationStopping);

app.MapControllers();
app.MapHealthChecks("/health");

await app.RunAsync();

public partial class Program { }
