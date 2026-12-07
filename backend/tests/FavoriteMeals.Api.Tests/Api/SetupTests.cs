using System.Net;
using FavoriteMeals.Api.Tests.Infrastructure;

namespace FavoriteMeals.Api.Tests.Api;

public class SetupTests
{
    [Fact]
    public async Task Setup_Database_CreatesFavoritesTable()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient(); // starts the app, which creates the table

        var columns = await factory.Database.GetColumnsAsync("Favorites");

        Assert.Equal(
            [
                ("MealId", "TEXT", false, true),
                ("Name", "TEXT", true, false),
                ("Category", "TEXT", false, false),
                ("Area", "TEXT", false, false),
                ("ThumbnailUrl", "TEXT", false, false),
                ("AddedAtUtc", "TEXT", true, false),
            ],
            columns.Select(c => (c.Name, c.Type, c.IsNotNull, c.IsPrimaryKey)));

        var row = new FavoriteRow
        {
            MealId = "52772",
            Name = "Teriyaki Chicken Casserole",
            Category = "Chicken",
            Area = null,
            ThumbnailUrl = null,
            AddedAtUtc = "2026-12-07T10:00:00.000Z",
        };
        await factory.Database.InsertFavoriteAsync(row);

        Assert.Equal([row], await factory.Database.GetFavoritesAsync());
    }

    [Fact]
    public async Task Setup_Health_Returns200()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
