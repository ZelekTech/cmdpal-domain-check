using System.IO;
using DomainCheck.Core;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace DomainCheck;

internal sealed partial class SettingsManager : JsonSettingsManager
{
    private static readonly string Namespace = "DomainCheck";

    private static string Namespaced(string propertyName) => $"{Namespace}.{propertyName}";

    private readonly TextSetting _tlds = new(
        Namespaced(nameof(Tlds)),
        "TLD list",
        "Comma-separated TLDs to check for a bare name such as mybusiness.",
        string.Join(", ", TldList.Default));

    private readonly TextSetting _registrarUrl = new(
        Namespaced(nameof(RegistrarSearchUrl)),
        "Registrar search URL",
        "Opened to buy a domain. Use {domain} as the placeholder.",
        RegistrarUrls.DefaultSearch);

    private readonly TextSetting _whoisUrl = new(
        Namespaced(nameof(WhoisUrl)),
        "WHOIS / RDAP page URL",
        "Human-readable lookup page. Use {domain} as the placeholder.",
        RegistrarUrls.IcannLookup);

    public string Tlds => string.IsNullOrWhiteSpace(_tlds.Value) ? string.Join(", ", TldList.Default) : _tlds.Value;

    public string RegistrarSearchUrl => string.IsNullOrWhiteSpace(_registrarUrl.Value)
        ? RegistrarUrls.DefaultSearch
        : _registrarUrl.Value;

    public string WhoisUrl => string.IsNullOrWhiteSpace(_whoisUrl.Value)
        ? RegistrarUrls.IcannLookup
        : _whoisUrl.Value;

    internal static string SettingsJsonPath()
    {
        var directory = Utilities.BaseSettingsPath("DomainCheck");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, "settings.json");
    }

    public SettingsManager()
    {
        FilePath = SettingsJsonPath();
        Settings.Add(_tlds);
        Settings.Add(_registrarUrl);
        Settings.Add(_whoisUrl);
        LoadSettings();
        Settings.SettingsChanged += (_, _) => SaveSettings();
    }
}
