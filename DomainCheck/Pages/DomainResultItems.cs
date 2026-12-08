using System;
using System.Collections.Generic;
using DomainCheck.Core;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace DomainCheck;

internal static class DomainResultItems
{
    public static IListItem[] Create(
        IReadOnlyList<DomainLookupResult> results,
        SettingsManager settings,
        string rawQuery)
    {
        if (results.Count == 0)
        {
            return
            [
                new ListItem(new NoOpCommand())
                {
                    Title = $"Couldn't parse \"{rawQuery}\" as a domain",
                    Subtitle = "Try a label like mybusiness or a name like mybusiness.com",
                },
            ];
        }

        var items = new IListItem[results.Count + 1];
        for (var i = 0; i < results.Count; i++)
        {
            items[i] = ToItem(results[i], settings);
        }

        items[^1] = new ListItem(new NoOpCommand())
        {
            Title = "Premium or for-sale domains can show as Taken",
            Subtitle = "RDAP reports registration, not list price or aftermarket status.",
        };

        return items;
    }

    private static ListItem ToItem(DomainLookupResult result, SettingsManager settings)
    {
        var registrar = RegistrarUrls.Expand(settings.RegistrarSearchUrl, result.Domain);
        var whois = RegistrarUrls.Expand(settings.WhoisUrl, result.Domain);
        var site = RegistrarUrls.Website(result.Domain);
        var cloudflare = RegistrarUrls.Expand(RegistrarUrls.CloudflareSearch, result.Domain);

        var primary = result.Status switch
        {
            DomainStatus.Available => new OpenUrlCommand(registrar) { Name = "Buy / search registrar" },
            DomainStatus.Taken => new OpenUrlCommand(site) { Name = "Open website" },
            _ => new OpenUrlCommand(whois) { Name = "Open WHOIS" },
        };

        var more = new List<CommandContextItem>
        {
            new(new CopyTextCommand(result.Domain) { Name = "Copy domain" }),
            new(new OpenUrlCommand(whois) { Name = "Open WHOIS / RDAP page" }),
            new(new OpenUrlCommand(registrar) { Name = "Open registrar search" }),
            new(new OpenUrlCommand(cloudflare) { Name = "Open Cloudflare Registrar" }),
        };

        if (!string.IsNullOrEmpty(result.RdapUrl))
        {
            more.Insert(1, new CommandContextItem(new OpenUrlCommand(result.RdapUrl) { Name = "Open registry RDAP" }));
        }

        if (result.Status == DomainStatus.Taken)
        {
            more.Add(new CommandContextItem(new OpenUrlCommand(site) { Name = "Open website" }));
        }

        return new ListItem(primary)
        {
            Title = result.Domain,
            Subtitle = Subtitle(result),
            Icon = new IconInfo(IconGlyph(result.Status)),
            Tags =
            [
                new Tag(result.Status.ToString())
                {
                    Foreground = ColorHelpers.FromRgb(
                        result.Status == DomainStatus.Available ? (byte)16 : result.Status == DomainStatus.Taken ? (byte)196 : (byte)120,
                        result.Status == DomainStatus.Available ? (byte)124 : result.Status == DomainStatus.Taken ? (byte)43 : (byte)120,
                        result.Status == DomainStatus.Available ? (byte)16 : result.Status == DomainStatus.Taken ? (byte)28 : (byte)120),
                },
            ],
            Details = new Details
            {
                Title = result.Domain,
                Body = DetailsBody(result),
            },
            MoreCommands = [.. more],
        };
    }

    private static string Subtitle(DomainLookupResult result) => result.Status switch
    {
        DomainStatus.Available => "Available — " + result.Detail,
        DomainStatus.Taken => "Taken — " + result.Detail,
        _ => "Unknown — " + result.Detail,
    };

    private static string IconGlyph(DomainStatus status) => status switch
    {
        DomainStatus.Available => "\uE73E",
        DomainStatus.Taken => "\uE711",
        _ => "\uE9CE",
    };

    private static string DetailsBody(DomainLookupResult result) => result.Status switch
    {
        DomainStatus.Available =>
            "No RDAP domain object was found (**HTTP 404**). This is **likely available**, but a registrar can still reject reserved, premium, or policy-blocked names.",
        DomainStatus.Taken =>
            "The registry RDAP service returned a domain object (**HTTP 200**). **Premium or for-sale domains can also show as Taken.**",
        _ =>
            "Status could not be determined (no RDAP server for this TLD, timeout, rate limit, or unexpected HTTP response).\n\n"
            + result.Detail,
    };
}
