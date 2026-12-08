using DomainCheck.Core;
using Xunit;

namespace DomainCheck.Tests;

public class IanaBootstrapParserTests
{
    private const string Sample = """
        {
          "description": "RDAP bootstrap file for Domain Name System registrations",
          "publication": "2026-12-02T20:00:03Z",
          "services": [
            [
              ["com", "net"],
              ["https://rdap.verisign.com/com/v1/", "http://rdap.verisign.com/net/v1/"]
            ],
            [
              ["org"],
              ["http://rdap.publicinterestregistry.org/rdap/"]
            ],
            [
              ["app", "dev"],
              ["https://rdap.nic.google/"]
            ]
          ]
        }
        """;

    [Fact]
    public void Prefers_https_and_keeps_trailing_slash()
    {
        var map = IanaBootstrapParser.Parse(Sample);
        Assert.Equal("https://rdap.verisign.com/com/v1/", map["com"]);
        Assert.Equal("https://rdap.verisign.com/com/v1/", map["net"]);
        Assert.Equal("https://rdap.nic.google/", map["app"]);
        Assert.Equal("https://rdap.nic.google/", map["DEV"]);
    }

    [Fact]
    public void Falls_back_to_http_when_https_is_absent()
    {
        var map = IanaBootstrapParser.Parse(Sample);
        Assert.Equal("http://rdap.publicinterestregistry.org/rdap/", map["org"]);
    }

    [Fact]
    public void Join_builds_rfc7482_domain_path()
    {
        Assert.Equal(
            "https://rdap.verisign.com/com/v1/domain/example.com",
            RdapUrls.Join("https://rdap.verisign.com/com/v1/", "Example.COM"));
        Assert.Equal(
            "https://rdap.nic.google/domain/foo.app",
            RdapUrls.Join("https://rdap.nic.google", "foo.app"));
    }

    [Fact]
    public void Empty_services_yields_empty_map()
    {
        var map = IanaBootstrapParser.Parse("""{"description":"x","services":[]}""");
        Assert.Empty(map);
    }
}
