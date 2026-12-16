namespace CedarWeb.Client.Components.CdMessage;

public sealed class CdMessageService
{
    private readonly CdMessageServiceOptions _options;
    private readonly List<CdMessageInfo> _visible = new();
    private readonly object _sync = new();

    public CdMessageService(CdMessageServiceOptions options)
    {
        _options = options;
    }

    public event Action? Changed;

    public int MaxVisible => Math.Max(1, _options.MaxVisible);

    public IReadOnlyList<CdMessageInfo> Visible
    {
        get
        {
            lock (_sync)
            {
                return _visible.ToArray();
            }
        }
    }

    /// <summary>Shows a message. When the visible limit is reached, the oldest message is removed.</summary>
    public Guid Show(CdMessageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var message = new CdMessageInfo
        {
            Id = Guid.NewGuid(),
            Text = options.Text,
            Style = options.Style,
            Icon = options.Icon,
            Position = options.Position,
            AutoDismiss = options.AutoDismiss,
            Duration = options.Duration,
        };

        lock (_sync)
        {
            while (_visible.Count >= MaxVisible)
            {
                _visible.RemoveAt(0);
            }

            _visible.Add(message);
        }

        Changed?.Invoke();
        return message.Id;
    }

    public Guid Show(
        string text,
        CdMessageStyle style = CdMessageStyle.Info,
        string? icon = "bi bi-info-circle-fill",
        CdMessagePosition position = CdMessagePosition.Top,
        bool autoDismiss = true,
        TimeSpan? duration = null)
    {
        return Show(new CdMessageOptions
        {
            Text = text,
            Style = style,
            Icon = icon,
            Position = position,
            AutoDismiss = autoDismiss,
            Duration = duration ?? TimeSpan.FromSeconds(3),
        });
    }

    public void Dismiss(Guid id)
    {
        var removed = false;
        lock (_sync)
        {
            var index = _visible.FindIndex(m => m.Id == id);
            if (index >= 0)
            {
                _visible.RemoveAt(index);
                removed = true;
            }
        }

        if (removed)
        {
            Changed?.Invoke();
        }
    }

    public void Clear()
    {
        var changed = false;
        lock (_sync)
        {
            if (_visible.Count > 0)
            {
                _visible.Clear();
                changed = true;
            }
        }

        if (changed)
        {
            Changed?.Invoke();
        }
    }
}
