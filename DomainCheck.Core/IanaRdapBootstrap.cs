using System.Text.Json;

namespace DomainCheck.Core;

public sealed class IanaRdapBootstrap : IRdapBootstrap, IDisposable
{
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromHours(24);

    private readonly IRdapHttp _http;
    private readonly string _cachePath;
    private readonly TimeSpan _ttl;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private IReadOnlyDictionary<string, string>? _map;
    private DateTimeOffset _loadedAt;

    public IanaRdapBootstrap(IRdapHttp http, string cacheDirectory, TimeSpan? ttl = null)
    {
        _http = http;
        Directory.CreateDirectory(cacheDirectory);
        _cachePath = Path.Combine(cacheDirectory, "rdap-dns.json");
        _ttl = ttl ?? DefaultTtl;
    }

    public async Task<string?> GetBaseUrlAsync(string tld, CancellationToken cancellationToken)
    {
        var map = await GetMapAsync(cancellationToken).ConfigureAwait(false);
        return map.TryGetValue(tld, out var url) ? url : null;
    }

    internal async Task<IReadOnlyDictionary<string, string>> GetMapAsync(CancellationToken cancellationToken)
    {
        if (IsFresh(_map, _loadedAt))
        {
            return _map!;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (IsFresh(_map, _loadedAt))
            {
                return _map!;
            }

            if (TryReadFile(out var fromFile, out var fileTime) && fromFile is not null && IsFresh(fromFile, fileTime))
            {
                _map = fromFile;
                _loadedAt = fileTime;
                return fromFile;
            }

            try
            {
                var json = await _http.GetStringAsync(new Uri(RdapUrls.IanaBootstrap), cancellationToken)
                    .ConfigureAwait(false);
                var parsed = IanaBootstrapParser.Parse(json);
                _map = parsed;
                _loadedAt = DateTimeOffset.UtcNow;
                await File.WriteAllTextAsync(_cachePath, json, cancellationToken).ConfigureAwait(false);
                return parsed;
            }
            catch (Exception) when (_map is not null)
            {
                return _map;
            }
            catch (Exception) when (fromFile is not null)
            {
                _map = fromFile;
                _loadedAt = fileTime;
                return fromFile;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    private bool IsFresh(IReadOnlyDictionary<string, string>? map, DateTimeOffset loadedAt)
        => map is not null && DateTimeOffset.UtcNow - loadedAt < _ttl;

    private bool TryReadFile(out IReadOnlyDictionary<string, string>? map, out DateTimeOffset writeTime)
    {
        map = null;
        writeTime = default;
        try
        {
            if (!File.Exists(_cachePath))
            {
                return false;
            }

            var info = new FileInfo(_cachePath);
            var json = File.ReadAllText(_cachePath);
            map = IanaBootstrapParser.Parse(json);
            writeTime = new DateTimeOffset(DateTime.SpecifyKind(info.LastWriteTimeUtc, DateTimeKind.Utc));
            return map.Count > 0;
        }
        catch (IOException)
        {
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
