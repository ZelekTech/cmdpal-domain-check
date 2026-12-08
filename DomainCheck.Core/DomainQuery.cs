namespace DomainCheck.Core;

public sealed record DomainQuery(string Label, string? PreferredTld)
{
    public string DisplayName => PreferredTld is null ? Label : $"{Label}.{PreferredTld}";
}
