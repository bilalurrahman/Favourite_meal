using System.Globalization;

namespace FavoriteMeals.Api.Domain;

/// <summary>
/// The one text form of a time, used in the database and the API:
/// <c>yyyy-MM-ddTHH:mm:ss.fffZ</c> in UTC. Sorting the text sorts by time.
/// </summary>
public static class UtcTimestamp
{
    private const string Format = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    public static string ToText(DateTimeOffset value) =>
        value.UtcDateTime.ToString(Format, CultureInfo.InvariantCulture);

    /// <summary>Reads text written by <see cref="ToText"/>. Throws <see cref="FormatException"/> on anything else.</summary>
    public static DateTimeOffset Parse(string text) =>
        DateTimeOffset.ParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
