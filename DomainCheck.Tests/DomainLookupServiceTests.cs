using DomainCheck.Core;
using Xunit;

namespace DomainCheck.Tests;

public class DomainLookupServiceTests
{
    [Fact]
    public async Task Parallel_lookup_uses_bootstrap_and_http_status()
    {
        var http = new FakeRdapHttp
        {
            StatusByUrl =
            {
                ["https://rdap.example/com/domain/mybusiness.com"] = RdapHttpResult.Ok(404),
                ["https://rdap.example/com/domain/mybusiness.net"] = RdapHttpResult.Ok(200),
                ["https://rdap.example/org/domain/mybusiness.org"] = RdapHttpResult.Ok(429),
            },
        };
        var bootstrap = new FakeBootstrap
        {
            BaseByTld =
            {
                ["com"] = "https://rdap.example/com/",
                ["net"] = "https://rdap.example/com/",
                ["org"] = "https://rdap.example/org/",
            },
        };

        var service = new DomainLookupService(http, bootstrap, TimeSpan.FromMinutes(2));
        var results = await service.LookupAsync("mybusiness", ["com", "net", "org"], CancellationToken.None);

        Assert.Equal(3, results.Count);
        Assert.Equal(DomainStatus.Available, results[0].Status);
        Assert.Equal("mybusiness.com", results[0].Domain);
        Assert.Equal(DomainStatus.Taken, results[1].Status);
        Assert.Equal(DomainStatus.Unknown, results[2].Status);
        Assert.Equal(3, http.StatusCalls);
        Assert.Equal(0, http.StringCalls);
    }

    [Fact]
    public async Task Cached_results_skip_a_second_http_call()
    {
        var http = new FakeRdapHttp
        {
            StatusByUrl =
            {
                ["https://rdap.example/com/domain/mybusiness.com"] = RdapHttpResult.Ok(200),
            },
        };
        var bootstrap = new FakeBootstrap { BaseByTld = { ["com"] = "https://rdap.example/com/" } };
        var service = new DomainLookupService(http, bootstrap, TimeSpan.FromMinutes(2));

        await service.LookupAsync("mybusiness.com", ["com"], CancellationToken.None);
        await service.LookupAsync("mybusiness.com", ["com"], CancellationToken.None);

        Assert.Equal(1, http.StatusCalls);
    }

    [Fact]
    public async Task Unknown_tld_does_not_call_rdap()
    {
        var http = new FakeRdapHttp();
        var bootstrap = new FakeBootstrap();
        var service = new DomainLookupService(http, bootstrap);

        var results = await service.LookupAsync("mybusiness.zz", ["zz"], CancellationToken.None);

        Assert.Single(results);
        Assert.Equal(DomainStatus.Unknown, results[0].Status);
        Assert.Equal(0, http.StatusCalls);
    }

    [Fact]
    public async Task Invalid_query_returns_empty()
    {
        var service = new DomainLookupService(new FakeRdapHttp(), new FakeBootstrap());
        var results = await service.LookupAsync("???", TldList.Default, CancellationToken.None);
        Assert.Empty(results);
    }

    private sealed class FakeBootstrap : IRdapBootstrap
    {
        public Dictionary<string, string> BaseByTld { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Task<string?> GetBaseUrlAsync(string tld, CancellationToken cancellationToken)
            => Task.FromResult(BaseByTld.TryGetValue(tld, out var url) ? url : null);
    }

    private sealed class FakeRdapHttp : IRdapHttp
    {
        public Dictionary<string, RdapHttpResult> StatusByUrl { get; } = new(StringComparer.OrdinalIgnoreCase);

        public int StatusCalls { get; private set; }

        public int StringCalls { get; private set; }

        public Task<RdapHttpResult> GetStatusAsync(Uri url, CancellationToken cancellationToken)
        {
            StatusCalls++;
            return Task.FromResult(
                StatusByUrl.TryGetValue(url.ToString(), out var result)
                    ? result
                    : RdapHttpResult.Error("unexpected url " + url));
        }

        public Task<string> GetStringAsync(Uri url, CancellationToken cancellationToken)
        {
            StringCalls++;
            return Task.FromResult("{}");
        }
    }
}
