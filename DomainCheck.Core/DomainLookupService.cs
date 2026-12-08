namespace DomainCheck.Core;

public sealed class DomainLookupService
{
    private readonly IRdapHttp _http;
    private readonly IRdapBootstrap _bootstrap;
    private readonly MemoryTtlCache<string, DomainLookupResult> _cache;

    public DomainLookupService(
        IRdapHttp http,
        IRdapBootstrap bootstrap,
        TimeSpan? resultCacheTtl = null)
    {
        _http = http;
        _bootstrap = bootstrap;
        _cache = new MemoryTtlCache<string, DomainLookupResult>(resultCacheTtl ?? TimeSpan.FromMinutes(2));
    }

    public async Task<IReadOnlyList<DomainLookupResult>> LookupAsync(
        string input,
        IReadOnlyList<string> tlds,
        CancellationToken cancellationToken)
    {
        var query = DomainQueryParser.Parse(input);
        if (query is null)
        {
            return [];
        }

        var candidates = DomainCandidates.Build(query, tlds);
        var tasks = candidates.Select(domain => LookupOneAsync(domain, cancellationToken));
        return await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    public async Task<DomainLookupResult> LookupOneAsync(string domain, CancellationToken cancellationToken)
    {
        var key = domain.ToLowerInvariant();
        if (_cache.TryGet(key, out var cached))
        {
            return cached;
        }

        var tld = RdapUrls.TldOf(key);
        string? rdapUrl = null;
        DomainLookupResult result;
        try
        {
            var baseUrl = await _bootstrap.GetBaseUrlAsync(tld, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrEmpty(baseUrl))
            {
                result = RdapAvailability.FromResponse(key, null, RdapHttpResult.Error("No RDAP server"));
            }
            else
            {
                rdapUrl = RdapUrls.Join(baseUrl, key);
                var response = await _http.GetStatusAsync(new Uri(rdapUrl), cancellationToken).ConfigureAwait(false);
                result = RdapAvailability.FromResponse(key, rdapUrl, response);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            result = new DomainLookupResult(key, DomainStatus.Unknown, rdapUrl, ex.Message);
        }

        var ttlStatus = result.Status;
        if (ttlStatus != DomainStatus.Unknown || result.Detail.Contains("429", StringComparison.Ordinal))
        {
            _cache.Set(key, result);
        }
        else if (result.Detail.Contains("No RDAP server", StringComparison.Ordinal))
        {
            _cache.Set(key, result);
        }

        return result;
    }
}
