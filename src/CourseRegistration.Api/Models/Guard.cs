namespace CourseRegistration.Api.Models;

/// <summary>Shared validation so every model rejects invalid state the same way.</summary>
internal static class Guard
{
    /// <summary>
    /// An identifier must be non-null, non-blank and have no leading/trailing whitespace.
    /// It is rejected rather than trimmed, so "CS101 " can never become a second key for "CS101".
    /// </summary>
    public static string Id(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Identifier is required.", paramName);
        if (value != value.Trim())
            throw new ArgumentException("Identifier must not have leading or trailing whitespace.", paramName);
        return value;
    }

    public static Guid NonEmpty(Guid value, string paramName) =>
        value == Guid.Empty ? throw new ArgumentException("Id must not be empty.", paramName) : value;

    public static DateTime Utc(DateTime value, string paramName) =>
        value.Kind == DateTimeKind.Utc ? value : throw new ArgumentException("Timestamp must be UTC (DateTimeKind.Utc).", paramName);

    public static IReadOnlySet<string> IdSet(IEnumerable<string>? values, string paramName)
    {
        ArgumentNullException.ThrowIfNull(values, paramName);
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var v in values) set.Add(Id(v, paramName));
        return set;
    }
}
