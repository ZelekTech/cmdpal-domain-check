using DomainCheck.Core;
using Xunit;

namespace DomainCheck.Tests;

public class DomainQueryParserTests
{
    [Theory]
    [InlineData("domain", true, "")]
    [InlineData("DOMAIN", true, "")]
    [InlineData("domain ", true, "")]
    [InlineData("domain mybusiness", true, "mybusiness")]
    [InlineData("domain  mybusiness.com", true, "mybusiness.com")]
    [InlineData("domain\tmybusiness", true, "mybusiness")]
    [InlineData("mybusiness", false, "")]
    [InlineData("domains mybusiness", false, "")]
    [InlineData("", false, "")]
    [InlineData(null, false, "")]
    public void Command_prefix_is_stripped(string? query, bool expected, string lookup)
    {
        var ok = DomainQueryParser.TryParseCommand(query, out var text);
        Assert.Equal(expected, ok);
        Assert.Equal(lookup, text);
    }

    [Theory]
    [InlineData("domain", false, "")]
    [InlineData("DOMAIN", false, "")]
    [InlineData("domain ", false, "")]
    [InlineData("domain\t", false, "")]
    [InlineData("domain mybusiness", true, "mybusiness")]
    [InlineData("domain  mybusiness.com", true, "mybusiness.com")]
    [InlineData("mybusiness", false, "")]
    [InlineData("", false, "")]
    [InlineData(null, false, "")]
    public void Fallback_is_hidden_unless_a_name_follows_domain(string? query, bool expected, string lookup)
    {
        var ok = DomainQueryParser.TryParseFallbackLookup(query, out var text);
        Assert.Equal(expected, ok);
        Assert.Equal(lookup, text);
    }

    [Fact]
    public void Bare_label_has_no_preferred_tld()
    {
        var query = DomainQueryParser.Parse("mybusiness");
        Assert.NotNull(query);
        Assert.Equal("mybusiness", query!.Label);
        Assert.Null(query.PreferredTld);
        Assert.Equal("mybusiness", query.DisplayName);
    }

    [Fact]
    public void Full_domain_splits_label_and_tld()
    {
        var query = DomainQueryParser.Parse("mybusiness.com");
        Assert.NotNull(query);
        Assert.Equal("mybusiness", query!.Label);
        Assert.Equal("com", query.PreferredTld);
        Assert.Equal("mybusiness.com", query.DisplayName);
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
