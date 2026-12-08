using DomainCheck.Core;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace DomainCheck;

internal sealed partial class DomainFallbackItem : FallbackCommandItem
{
    private const string FallbackId = "com.cmdpal.domaincheck.fallback";
    private readonly DomainCheckPage _page;

    public DomainFallbackItem(DomainCheckPage page)
        : base(page, "Check domain availability", FallbackId)
    {
        _page = page;
        Title = string.Empty;
        Subtitle = string.Empty;
        Icon = page.Icon;
    }

    public override void UpdateQuery(string query)
    {
        if (!DomainQueryParser.TryParseFallbackLookup(query, out var lookup))
        {
            Title = string.Empty;
            Subtitle = string.Empty;
            _page.SeedQuery(string.Empty);
            return;
        }

        _page.SeedQuery(lookup);
        Title = $"Check {lookup}";
        Subtitle = "RDAP availability";
    }
}
