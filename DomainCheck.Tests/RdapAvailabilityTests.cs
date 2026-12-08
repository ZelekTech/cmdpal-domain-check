using DomainCheck.Core;
using Xunit;

namespace DomainCheck.Tests;

public class RdapAvailabilityTests
{
    [Theory]
    [InlineData(200, DomainStatus.Taken)]
    [InlineData(404, DomainStatus.Available)]
    [InlineData(400, DomainStatus.Unknown)]
    [InlineData(401, DomainStatus.Unknown)]
    [InlineData(403, DomainStatus.Unknown)]
    [InlineData(429, DomainStatus.Unknown)]
    [InlineData(500, DomainStatus.Unknown)]
    [InlineData(0, DomainStatus.Unknown)]
    public void HttpStatus_maps_to_availability(int status, DomainStatus expected)
    {
        Assert.Equal(expected, RdapAvailability.FromHttpStatus(status));
    }

    [Fact]
    public void Missing_rdap_server_is_unknown()
    {
        var result = RdapAvailability.FromResponse("example.invalid", null, RdapHttpResult.Ok(404));
        Assert.Equal(DomainStatus.Unknown, result.Status);
        Assert.Contains("No RDAP server", result.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Timeout_is_unknown()
    {
        var result = RdapAvailability.FromResponse(
            "example.com",
            "https://rdap.example/domain/example.com",
            RdapHttpResult.Timeout());
        Assert.Equal(DomainStatus.Unknown, result.Status);
        Assert.Equal("Timed out", result.Detail);
    }

    [Fact]
    public void Transport_error_is_unknown()
    {
        var result = RdapAvailability.FromResponse(
            "example.com",
            "https://rdap.example/domain/example.com",
            RdapHttpResult.Error("connection reset"));
        Assert.Equal(DomainStatus.Unknown, result.Status);
        Assert.Equal("connection reset", result.Detail);
    }

    [Fact]
    public void Not_found_is_available()
    {
        var result = RdapAvailability.FromResponse(
            "likely-free-name.com",
            "https://rdap.verisign.com/com/v1/domain/likely-free-name.com",
            RdapHttpResult.Ok(404));
        Assert.Equal(DomainStatus.Available, result.Status);
        Assert.Contains("404", result.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Found_is_taken()
    {
        var result = RdapAvailability.FromResponse(
            "example.com",
            "https://rdap.verisign.com/com/v1/domain/example.com",
            RdapHttpResult.Ok(200));
        Assert.Equal(DomainStatus.Taken, result.Status);
        Assert.Contains("premium", result.Detail, StringComparison.OrdinalIgnoreCase);
    }
}
