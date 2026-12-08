using System;
using System.Threading;
using System.Threading.Tasks;
using DomainCheck.Core;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace DomainCheck;

internal sealed partial class DomainCheckPage : DynamicListPage, IDisposable
{
    private const int DebounceMs = 280;

    private readonly SettingsManager _settings;
    private readonly DomainLookupService _lookup;
    private readonly IListItem[] _helpItems;

    private CancellationTokenSource? _cts;
    private IListItem[] _items;
    private string? _seedQuery;

    public DomainCheckPage(SettingsManager settings, DomainLookupService lookup)
    {
        _settings = settings;
        _lookup = lookup;
        Icon = new IconInfo("\uE774");
        Title = "Check domain";
        Name = "Check";
        PlaceholderText = "mybusiness or mybusiness.com";
        _helpItems = CreateHelpItems();
        _items = _helpItems;
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    public void SeedQuery(string query) => _seedQuery = query;

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        _seedQuery = null;
        QueueLookup(newSearch);
    }

    public override IListItem[] GetItems()
    {
        if (!string.IsNullOrWhiteSpace(_seedQuery) && string.IsNullOrWhiteSpace(SearchText))
        {
            QueueLookup(_seedQuery);
            _seedQuery = null;
        }

        return _items;
    }

    private void QueueLookup(string raw)
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        if (DomainQueryParser.TryParseCommand(raw, out var stripped))
        {
            raw = stripped;
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            IsLoading = false;
            _items = _helpItems;
            RaiseItemsChanged();
            return;
        }

        IsLoading = true;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(DebounceMs, token).ConfigureAwait(false);
                var tlds = TldList.Parse(_settings.Tlds);
                var results = await _lookup.LookupAsync(raw, tlds, token).ConfigureAwait(false);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                _items = DomainResultItems.Create(results, _settings, raw);
                IsLoading = false;
                RaiseItemsChanged();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }

                IsLoading = false;
                _items =
                [
                    new ListItem(new NoOpCommand())
                    {
                        Title = "Lookup failed",
                        Subtitle = ex.Message,
                    },
                ];
                RaiseItemsChanged();
            }
        }, token);
    }

    private static IListItem[] CreateHelpItems() =>
    [
        new ListItem(new NoOpCommand())
        {
            Title = "Type a name to check availability",
            Subtitle = "Examples: mybusiness  ·  mybusiness.com  ·  from home: domain mybusiness",
        },
        new ListItem(new NoOpCommand())
        {
            Title = "Premium or for-sale domains can show as Taken",
            Subtitle = "RDAP 404 ≈ available, 200 ≈ taken. No API keys. Results are cached briefly.",
        },
    ];
}
