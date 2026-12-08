using DomainCheck.Core;
using Xunit;

namespace DomainCheck.Tests;

public class DomainQueryParserTests
{
    [Theory]
    [InlineData("domain", true, "")]
    [InlineData("DOMAIN", true, "")]
    [InlineData("domain ellisteam", true, "ellisteam")]
    [InlineData("domain  ellisteam.com", true, "ellisteam.com")]
    [InlineData("domain\tellisteam", true, "ellisteam")]
    [InlineData("ellisteam", false, "")]
    [InlineData("domains ellisteam", false, "")]
    [InlineData("", false, "")]
    [InlineData(null, false, "")]
    public void Command_prefix_is_stripped(string? query, bool expected, string lookup)
    {
        var ok = DomainQueryParser.TryParseCommand(query, out var text);
        Assert.Equal(expected, ok);
        Assert.Equal(lookup, text);
    }

    [Fact]
    public void Bare_label_has_no_preferred_tld()
    {
        var query = DomainQueryParser.Parse("ellisteam");
        Assert.NotNull(query);
        Assert.Equal("ellisteam", query!.Label);
        Assert.Null(query.PreferredTld);
        Assert.Equal("ellisteam", query.DisplayName);
    }

    [Fact]
    public void Full_domain_splits_label_and_tld()
    {
        var query = DomainQueryParser.Parse("ellisteam.com");
        Assert.NotNull(query);
        Assert.Equal("ellisteam", query!.Label);
        Assert.Equal("com", query.PreferredTld);
        Assert.Equal("ellisteam.com", query.DisplayName);
    }

    [Fact]
    public void Www_and_scheme_are_stripped()
    {
        var query = DomainQueryParser.Parse("https://www.Example.COM/path?q=1");
        Assert.NotNull(query);
        Assert.Equal("example", query!.Label);
        Assert.Equal("com", query.PreferredTld);
    }

    [Fact]
    public void Idn_is_converted_to_punycode()
    {
        var query = DomainQueryParser.Parse("bücher.de");
        Assert.NotNull(query);
        Assert.Equal("xn--bcher-kva", query!.Label);
        Assert.Equal("de", query.PreferredTld);
    }

    [Theory]
    [InlineData("-bad")]
    [InlineData("bad-")]
    [InlineData("has_underscore")]
    [InlineData("not a domain!")]
    [InlineData("")]
    public void Invalid_input_returns_null(string input)
    {
        Assert.Null(DomainQueryParser.Parse(input));
    }
}
