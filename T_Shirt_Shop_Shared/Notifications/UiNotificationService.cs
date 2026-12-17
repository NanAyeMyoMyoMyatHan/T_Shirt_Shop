namespace T_Shirt_Shop_Shared.Notifications;

public enum UiNotificationType
{
    None = 0,
    Success = 1,
    Info = 2,
    Warning = 3,
    Error = 4
}

public sealed class UiNotificationItem
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public UiNotificationType Type { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;
}

public sealed class UiNotificationService : IDisposable
{
    private const int DefaultAutoDismissMilliseconds = 4500;
    private const int MaxVisibleNotifications = 4;

    private readonly object _syncRoot = new();
    private readonly List<UiNotificationItem> _items = new();
    private bool _isDisposed;

    public event Action? OnChange;

    public IReadOnlyList<UiNotificationItem> Items
    {
        get
        {
            lock (_syncRoot)
            {
                return _items.ToList();
            }
        }
    }

    public void ShowSuccess(string message, string title = "Success")
    {
        Show(UiNotificationType.Success, title, message);
    }

    public void ShowInfo(string message, string title = "Notification")
    {
        Show(UiNotificationType.Info, title, message);
    }

    public void ShowWarning(string message, string title = "Warning")
    {
        Show(UiNotificationType.Warning, title, message);
    }

    public void ShowError(string message, string title = "Error")
    {
        Show(UiNotificationType.Error, title, message, autoDismissMilliseconds: 6000);
    }

    public void Show(
        UiNotificationType type,
        string title,
        string message,
        int autoDismissMilliseconds = DefaultAutoDismissMilliseconds)
    {
        if (_isDisposed || string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var effectiveType = type == UiNotificationType.None ? UiNotificationType.Info : type;
        var item = new UiNotificationItem
        {
            Type = effectiveType,
            Title = string.IsNullOrWhiteSpace(title) ? GetDefaultTitle(effectiveType) : title.Trim(),
            Message = message.Trim()
        };

        lock (_syncRoot)
        {
            if (_items.Count >= MaxVisibleNotifications)
            {
                _items.RemoveAt(0);
            }

            _items.Add(item);
        }

        NotifyStateChanged();

        if (autoDismissMilliseconds > 0)
        {
            _ = AutoDismissAsync(item.Id, autoDismissMilliseconds);
        }
    }

    public void Dismiss(Guid id)
    {
        var removed = false;
        lock (_syncRoot)
        {
            removed = _items.RemoveAll(item => item.Id == id) > 0;
        }

        if (removed)
        {
            NotifyStateChanged();
        }
    }

    public void Clear()
    {
        var hadItems = false;
        lock (_syncRoot)
        {
            hadItems = _items.Count > 0;
            _items.Clear();
        }

        if (hadItems)
        {
            NotifyStateChanged();
        }
    }

    public void Dispose()
    {
        _isDisposed = true;
    }

    private async Task AutoDismissAsync(Guid id, int delayMilliseconds)
    {
        try
        {
            await Task.Delay(delayMilliseconds);
            if (!_isDisposed)
            {
                Dismiss(id);
            }
        }
        catch
        {
            // Ignore background delay cancellation on circuit teardown.
        }
    }

    private void NotifyStateChanged()
    {
        OnChange?.Invoke();
    }

    private static string GetDefaultTitle(UiNotificationType type)
    {
        return type switch
        {
            UiNotificationType.Success => "Success",
            UiNotificationType.Warning => "Warning",
            UiNotificationType.Error => "Error",
            _ => "Notification"
        };
    }
}
