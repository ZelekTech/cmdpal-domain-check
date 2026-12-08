namespace DomainCheck.Core;

public static class TldList
{
    public static readonly IReadOnlyList<string> Default =
    [
        "com", "net", "org", "co", "io", "us", "biz", "info", "dev", "app",
    ];

    public static IReadOnlyList<string> Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Default;
        }

        var parsed = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parts = text.Split([',', ';', ' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var tld = part.Trim().TrimStart('.').ToLowerInvariant();
            if (tld.Length == 0 || !seen.Add(tld))
            {
                continue;
            }

            parsed.Add(tld);
        }

        return parsed.Count == 0 ? Default : parsed;
    }
}
