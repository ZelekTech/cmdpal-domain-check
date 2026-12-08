namespace DomainCheck.Core;

public sealed class RdapHttpClient : IRdapHttp, IDisposable
{
    public const string UserAgent = "CmdPal.DomainCheck/1.0 (RDAP domain availability; no telemetry)";

    private readonly HttpClient _http;

    public RdapHttpClient(TimeSpan timeout)
        : this(CreateClient(timeout))
    {
    }

    public RdapHttpClient(HttpClient http)
    {
        _http = http;
        if (_http.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);
        }

        if (_http.DefaultRequestHeaders.Accept.Count == 0)
        {
            _http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/rdap+json, application/json");
        }
    }

    public async Task<RdapHttpResult> GetStatusAsync(Uri url, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var response = await _http.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken)
                .ConfigureAwait(false);
            return RdapHttpResult.Ok((int)response.StatusCode);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return RdapHttpResult.Timeout();
        }
        catch (HttpRequestException ex)
        {
            return RdapHttpResult.Error(ex.Message);
        }
        catch (TaskCanceledException)
        {
            return RdapHttpResult.Timeout();
        }
    }

    public async Task<string> GetStringAsync(Uri url, CancellationToken cancellationToken)
    {
        return await _http.GetStringAsync(url, cancellationToken).ConfigureAwait(false);
    }

    public void Dispose() => _http.Dispose();

    private static HttpClient CreateClient(TimeSpan timeout)
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = true,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            MaxConnectionsPerServer = 8,
        };

        return new HttpClient(handler)
        {
            Timeout = timeout,
        };
    }
}
