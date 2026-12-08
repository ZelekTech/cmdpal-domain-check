using System.Globalization;

namespace DomainCheck.Core;

public static class DomainQueryParser
{
    public const string CommandPrefix = "domain";

    /// <summary>
    /// Strips the <c>domain</c> command word used in Command Palette
    /// (<c>domain mybusiness</c> or <c>domain mybusiness.com</c>).
    /// Returns false when the query is not this command.
    /// Bare <c>domain</c> still matches, with an empty lookup.
    /// </summary>
    public static bool TryParseCommand(string? query, out string lookupText)
    {
        lookupText = string.Empty;
        if (string.IsNullOrWhiteSpace(query))
        {
            return false;
        }

        var trimmed = query.Trim();
        if (trimmed.Equals(CommandPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (trimmed.Length > CommandPrefix.Length
            && trimmed.StartsWith(CommandPrefix, StringComparison.OrdinalIgnoreCase)
            && char.IsWhiteSpace(trimmed[CommandPrefix.Length]))
        {
            lookupText = trimmed[(CommandPrefix.Length + 1)..].Trim();
            return true;
        }

        return false;
    }

    /// <summary>
    /// True when the home-list fallback should appear: <c>domain {name}</c>
    /// with a non-empty name. Bare <c>domain</c> is hidden so it does not
    /// duplicate the top-level page.
    /// </summary>
    public static bool TryParseFallbackLookup(string? query, out string lookupText)
    {
        if (!TryParseCommand(query, out lookupText) || string.IsNullOrWhiteSpace(lookupText))
        {
            lookupText = string.Empty;
            return false;
        }

        return true;
    }

    public static DomainQuery? Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var host = ExtractHost(input.Trim());
        if (host is null)
        {
            return null;
        }

        if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) && host.Length > 4)
        {
            host = host[4..];
        }

        string ascii;
        try
        {
            var idn = new IdnMapping { UseStd3AsciiRules = true };
            ascii = idn.GetAscii(host).Trim('.').ToLowerInvariant();
        }
        catch (ArgumentException)
        {
            return null;
        }

        if (ascii.Length is 0 or > 253 || ascii.Contains("..", StringComparison.Ordinal))
        {
            return null;
        }

        var labels = ascii.Split('.');
        if (labels.Any(static l => !IsValidLabel(l)))
        {
            return null;
        }

        if (labels.Length == 1)
        {
            return new DomainQuery(labels[0], PreferredTld: null);
        }

        var tld = labels[^1];
        var label = string.Join('.', labels, 0, labels.Length - 1);
        return new DomainQuery(label, tld);
    }

    internal static bool IsValidLabel(string label)
    {
        if (label.Length is 0 or > 63 || label[0] == '-' || label[^1] == '-')
        {
            return false;
        }

        foreach (var c in label)
        {
            if (c is not ((>= 'a' and <= 'z') or (>= '0' and <= '9') or '-'))
            {
                return false;
            }
        }

        return true;
    }

    private static string? ExtractHost(string input)
    {
        if (input.Contains("://", StringComparison.Ordinal))
        {
            if (!Uri.TryCreate(input, UriKind.Absolute, out var uri))
            {
                return null;
            }

            return string.IsNullOrEmpty(uri.IdnHost) ? uri.Host : uri.IdnHost;
        }

        var cut = input.IndexOfAny(['/', '?', '#']);
        if (cut >= 0)
        {
            input = input[..cut];
        }

        return string.IsNullOrWhiteSpace(input) ? null : input.Trim().TrimEnd('.');
    }
}
