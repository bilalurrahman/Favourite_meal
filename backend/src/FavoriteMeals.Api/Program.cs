using FavoriteMeals.Api.Contracts;
using FavoriteMeals.Api.Data;
using FavoriteMeals.Api.Errors;
using FavoriteMeals.Api.MealDb;
using FavoriteMeals.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
    {
        // Without this filter, a body that isn't JSON gets MVC's own 415 response. Removing it
        // sends that case to the factory below, so it is a 400 INVALID_REQUEST like any other
        // malformed body (spec section 4).
        foreach (var filter in options.Filters.OfType<UnsupportedContentTypeFilter>().ToList())
        {
            options.Filters.Remove(filter);
        }
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // A body that can't be read (bad JSON, wrong types, not JSON) gets the { code, message } shape too.
        options.InvalidModelStateResponseFactory = _ =>
            new BadRequestObjectResult(ErrorResponse.InvalidBody) { ContentTypes = { "application/json" } };
    });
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
builder.Services.AddSingleton<IFavoritesRepository, FavoritesRepository>();
builder.Services.AddScoped<MealSearchService>();
builder.Services.AddScoped<FavoritesService>();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
// UseExceptionHandler() needs a fallback to start. ApiExceptionHandler handles
// every exception, so this ProblemDetails fallback never writes a response.
builder.Services.AddProblemDetails();

builder.Services.AddHttpClient<IMealDbClient, MealDbClient>((services, client) =>
{
    var baseUrl = services.GetRequiredService<IConfiguration>()["TheMealDb:BaseUrl"]
        ?? throw new InvalidOperationException("'TheMealDb:BaseUrl' is not configured.");

    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = MealDbClient.Timeout;
});

var app = builder.Build();

await app.Services.GetRequiredService<DatabaseInitializer>()
    .InitializeAsync(app.Lifetime.ApplicationStopping);

app.UseExceptionHandler();

app.MapControllers();
app.MapHealthChecks("/health");

await app.RunAsync();

public partial class Program { }
