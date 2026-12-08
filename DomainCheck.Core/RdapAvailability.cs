namespace DomainCheck.Core;

/// <summary>
/// Maps an RDAP HTTP outcome to availability. RFC 7480/9083: 404 means the
/// object was not found at the registry; 200 means a domain object was returned.
/// </summary>
public static class RdapAvailability
{
    public static DomainStatus FromHttpStatus(int statusCode) => statusCode switch
    {
        200 => DomainStatus.Taken,
        404 => DomainStatus.Available,
        _ => DomainStatus.Unknown,
    };

    public static DomainLookupResult FromResponse(string domain, string? rdapUrl, RdapHttpResult response)
    {
        if (string.IsNullOrEmpty(rdapUrl))
        {
            return new DomainLookupResult(domain, DomainStatus.Unknown, rdapUrl, "No RDAP server for this TLD");
        }

        if (response.TimedOut)
        {
            return new DomainLookupResult(domain, DomainStatus.Unknown, rdapUrl, "Timed out");
        }

        if (response.TransportError)
        {
            return new DomainLookupResult(domain, DomainStatus.Unknown, rdapUrl, response.ErrorDetail ?? "Network error");
        }

        var status = FromHttpStatus(response.StatusCode);
        var detail = status switch
        {
            DomainStatus.Taken => "RDAP 200 — registered (premium/for-sale names can also show Taken)",
            DomainStatus.Available => "RDAP 404 — no registration found",
            _ => $"RDAP HTTP {response.StatusCode}",
        };

        return new DomainLookupResult(domain, status, rdapUrl, detail);
    }
}

public sealed record DomainLookupResult(
    string Domain,
    DomainStatus Status,
    string? RdapUrl,
    string Detail);

public sealed record RdapHttpResult(
    int StatusCode,
    bool TimedOut = false,
    bool TransportError = false,
    string? ErrorDetail = null)
{
    public static RdapHttpResult Ok(int statusCode) => new(statusCode);

    public static RdapHttpResult Timeout() => new(0, TimedOut: true);

    public static RdapHttpResult Error(string detail) => new(0, TransportError: true, ErrorDetail: detail);
}
