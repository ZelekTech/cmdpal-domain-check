namespace DomainCheck.Core;

public static class RegistrarUrls
{
    public const string DefaultSearch = "https://www.godaddy.com/domainsearch/find?domainToCheck={domain}";
    public const string CloudflareSearch = "https://dash.cloudflare.com/?to=/:account/domains/register/{domain}";
    public const string IcannLookup = "https://lookup.icann.org/en/lookup?q={domain}";

    public static string Expand(string template, string domain)
        => template.Replace("{domain}", Uri.EscapeDataString(domain), StringComparison.Ordinal);

    public static string Website(string domain) => "https://" + domain;
}
