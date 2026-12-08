using DomainCheck.Core;
using Xunit;

namespace DomainCheck.Tests;

public class TldListTests
{
    [Fact]
    public void Default_set_matches_product_list()
    {
        Assert.Equal(
            ["com", "net", "org", "co", "io", "us", "biz", "info", "dev", "app"],
            TldList.Default);
    }

    [Fact]
    public void Empty_or_whitespace_falls_back_to_defaults()
    {
        Assert.Same(TldList.Default, TldList.Parse("  "));
        Assert.Same(TldList.Default, TldList.Parse(null));
    }

    [Fact]
    public void Parses_mixed_separators_and_dots()
    {
        var tlds = TldList.Parse(".COM, net; .Org io");
        Assert.Equal(["com", "net", "org", "io"], tlds);
    }

    [Fact]
    public void Deduplicates_case_insensitively()
    {
        var tlds = TldList.Parse("com, COM, Com");
        Assert.Equal(["com"], tlds);
    }
}
