using DomainCheck.Core;
using Xunit;

namespace DomainCheck.Tests;

public class DomainCandidatesTests
{
    private static readonly string[] Tlds = ["com", "net", "org"];

    [Fact]
    public void Bare_label_expands_configured_tlds()
    {
        var query = new DomainQuery("mybusiness", null);
        Assert.Equal(
            ["mybusiness.com", "mybusiness.net", "mybusiness.org"],
            DomainCandidates.Build(query, Tlds));
    }

    [Fact]
    public void Full_domain_is_checked_first_then_other_tlds()
    {
        var query = new DomainQuery("mybusiness", "com");
        Assert.Equal(
            ["mybusiness.com", "mybusiness.net", "mybusiness.org"],
            DomainCandidates.Build(query, Tlds));
    }

    [Fact]
    public void Preferred_tld_outside_the_list_still_comes_first()
    {
        var query = new DomainQuery("mybusiness", "io");
        Assert.Equal(
            ["mybusiness.io", "mybusiness.com", "mybusiness.net", "mybusiness.org"],
            DomainCandidates.Build(query, Tlds));
    }

    [Fact]
    public void Duplicate_preferred_tld_is_not_repeated()
    {
        var query = new DomainQuery("mybusiness", "net");
        Assert.Equal(
            ["mybusiness.net", "mybusiness.com", "mybusiness.org"],
            DomainCandidates.Build(query, Tlds));
    }
}
