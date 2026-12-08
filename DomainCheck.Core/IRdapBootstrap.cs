namespace DomainCheck.Core;

public interface IRdapBootstrap
{
    Task<string?> GetBaseUrlAsync(string tld, CancellationToken cancellationToken);
}
