namespace DomainCheck.Core;

public static class RdapUrls
{
    public const string IanaBootstrap = "https://data.iana.org/rdap/dns.json";

    public static string Join(string baseUrl, string domain)
    {
        var root = baseUrl.TrimEnd('/') + "/";
        return root + "domain/" + domain.ToLowerInvariant();
    }

    public static string TldOf(string domain)
    {
        var dot = domain.LastIndexOf('.');
        return dot < 0 ? domain : domain[(dot + 1)..];
    }
}
