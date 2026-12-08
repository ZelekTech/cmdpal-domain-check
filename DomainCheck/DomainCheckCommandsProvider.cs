using System;
using System.IO;
using DomainCheck.Core;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace DomainCheck;

public partial class DomainCheckCommandsProvider : CommandProvider
{
    private readonly SettingsManager _settingsManager = new();
    private readonly ICommandItem[] _commands;
    private readonly IFallbackCommandItem[] _fallbacks;

    public DomainCheckCommandsProvider()
    {
        DisplayName = "Domain Check";
        Id = "com.cmdpal.domaincheck";
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");

        var cacheDir = Path.Combine(Utilities.BaseSettingsPath("DomainCheck"), "cache");
        var http = new RdapHttpClient(TimeSpan.FromMilliseconds(2500));
        var bootstrap = new IanaRdapBootstrap(http, cacheDir);
        var lookup = new DomainLookupService(http, bootstrap);
        var page = new DomainCheckPage(_settingsManager, lookup);

        _commands =
        [
            new CommandItem(page)
            {
                Title = "Check domain",
                Subtitle = "domain mybusiness  ·  RDAP availability",
                MoreCommands = [new CommandContextItem(_settingsManager.Settings.SettingsPage)],
            },
        ];
        _fallbacks = [new DomainFallbackItem(page)];
        Settings = _settingsManager.Settings;
    }

    public override ICommandItem[] TopLevelCommands() => _commands;

    public override IFallbackCommandItem[] FallbackCommands() => _fallbacks;
}
