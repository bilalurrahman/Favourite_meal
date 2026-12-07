namespace FavoriteMeals.Api.MealDb;

/// <summary>
/// TheMealDB timed out, could not be reached, returned a non-2xx status, or sent unreadable JSON.
/// </summary>
public sealed class MealDbUnavailableException : Exception
{
    public MealDbUnavailableException(string message)
        : base(message)
    {
    }

    public MealDbUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
