namespace DomainCheck.Core;

public interface IRdapHttp
{
    Task<RdapHttpResult> GetStatusAsync(Uri url, CancellationToken cancellationToken);

    Task<string> GetStringAsync(Uri url, CancellationToken cancellationToken);
}
