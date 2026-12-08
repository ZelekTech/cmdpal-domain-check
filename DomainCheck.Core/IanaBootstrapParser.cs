using System.Text.Json;

namespace DomainCheck.Core;

public static class IanaBootstrapParser
{
    public static IReadOnlyDictionary<string, string> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!doc.RootElement.TryGetProperty("services", out var services)
            || services.ValueKind != JsonValueKind.Array)
        {
            return map;
        }

        foreach (var service in services.EnumerateArray())
        {
            if (service.ValueKind != JsonValueKind.Array || service.GetArrayLength() < 2)
            {
                continue;
            }

            var tlds = service[0];
            var urls = service[1];
            var baseUrl = PickHttpsUrl(urls);
            if (baseUrl is null || tlds.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            if (!baseUrl.EndsWith('/'))
            {
                baseUrl += "/";
            }

            foreach (var tld in tlds.EnumerateArray())
            {
                var name = tld.GetString();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    map[name] = baseUrl;
                }
            }
        }

        return map;
    }

    private static string? PickHttpsUrl(JsonElement urls)
    {
        if (urls.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        string? fallback = null;
        foreach (var url in urls.EnumerateArray())
        {
            var value = url.GetString();
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            fallback ??= value;
            if (value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }
        }

        return fallback;
    }
}
