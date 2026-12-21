using System.Text.Json;
using Microsoft.JSInterop;

namespace Customer_Ui.Services;

public sealed class StorefrontStateService
{
    private const string WishlistStoragePrefix = "teelove.wishlist.v1";

    private readonly HashSet<int> _wishlistIds = new();
    private string _activeStorageKey = $"{WishlistStoragePrefix}.guest";
    private bool _wishlistLoaded;

    public int CartCount { get; private set; }

    public IReadOnlyCollection<int> WishlistIds => _wishlistIds;

    public event Action? OnChange;

    public void SetCartCount(int count)
    {
        CartCount = Math.Max(0, count);
        OnChange?.Invoke();
    }

    public void SetCustomerScope(int? userId)
    {
        var nextKey = userId.HasValue && userId.Value > 0
            ? $"{WishlistStoragePrefix}.user.{userId.Value}"
            : $"{WishlistStoragePrefix}.guest";

        if (string.Equals(_activeStorageKey, nextKey, StringComparison.Ordinal))
        {
            return;
        }

        _activeStorageKey = nextKey;
        _wishlistIds.Clear();
        _wishlistLoaded = false;
        OnChange?.Invoke();
    }

    public bool IsWishlisted(int productId) => _wishlistIds.Contains(productId);

    public async Task EnsureWishlistLoadedAsync(IJSRuntime jsRuntime)
    {
        if (_wishlistLoaded)
        {
            return;
        }

        try
        {
            var json = await jsRuntime.InvokeAsync<string?>("localStorage.getItem", _activeStorageKey);
            if (!string.IsNullOrWhiteSpace(json))
            {
                var ids = JsonSerializer.Deserialize<List<int>>(json);
                if (ids is not null)
                {
                    foreach (var id in ids)
                    {
                        _wishlistIds.Add(id);
                    }
                }
            }
        }
        catch
        {
            // Ignore during prerender or restricted storage
        }
        finally
        {
            _wishlistLoaded = true;
            OnChange?.Invoke();
        }
    }

    public async Task<bool> ToggleWishlistAsync(int productId, IJSRuntime jsRuntime)
    {
        await EnsureWishlistLoadedAsync(jsRuntime);

        bool added;
        if (!_wishlistIds.Add(productId))
        {
            _wishlistIds.Remove(productId);
            added = false;
        }
        else
        {
            added = true;
        }

        try
        {
            var json = JsonSerializer.Serialize(_wishlistIds.ToArray());
            await jsRuntime.InvokeVoidAsync("localStorage.setItem", _activeStorageKey, json);
        }
        catch
        {
            // Ignore storage errors
        }

        OnChange?.Invoke();
        return added;
    }
}
