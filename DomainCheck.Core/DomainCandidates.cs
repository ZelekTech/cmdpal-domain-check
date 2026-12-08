namespace DomainCheck.Core;

public static class DomainCandidates
{
    public static IReadOnlyList<string> Build(DomainQuery query, IReadOnlyList<string> tlds)
    {
        var result = new List<string>(tlds.Count + 1);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (query.PreferredTld is not null)
        {
            Add(result, seen, $"{query.Label}.{query.PreferredTld}");
        }

        foreach (var tld in tlds)
        {
            Add(result, seen, $"{query.Label}.{tld}");
        }

        return result;
    }

    private static void Add(List<string> result, HashSet<string> seen, string domain)
    {
        if (seen.Add(domain))
        {
            result.Add(domain);
        }
    }
}
