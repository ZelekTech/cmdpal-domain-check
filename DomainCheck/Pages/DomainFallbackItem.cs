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
        if (!DomainQueryParser.TryParseCommand(query, out var lookup))
        {
            Title = string.Empty;
            Subtitle = string.Empty;
            return;
        }

        _page.SeedQuery(lookup);
        if (string.IsNullOrWhiteSpace(lookup))
        {
            Title = "Check domain availability";
            Subtitle = "Type a name after domain, e.g. domain ellisteam";
            return;
        }

        Title = $"Check domain: {lookup}";
        Subtitle = "Look up availability via RDAP";
    }
}
