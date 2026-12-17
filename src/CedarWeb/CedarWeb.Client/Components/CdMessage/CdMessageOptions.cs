namespace CedarWeb.Client.Components.CdMessage;

public sealed class CdMessageOptions
{
    public string Text { get; set; } = "";

    public CdMessageStyle Style { get; set; } = CdMessageStyle.Info;

    /// <summary>Bootstrap Icons class, e.g. "bi bi-info-circle-fill". Use null or empty to hide the icon.</summary>
    public string? Icon { get; set; } = "bi bi-info-circle-fill";

    public CdMessagePosition Position { get; set; } = CdMessagePosition.Top;

    public bool AutoDismiss { get; set; } = true;

    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(2);
}

public sealed class CdMessageServiceOptions
{
    /// <summary>Maximum number of messages visible at the same time. Defaults to 3.</summary>
    public int MaxVisible { get; set; } = 3;
}

public sealed class CdMessageInfo
{
    public Guid Id { get; init; }

    public string Text { get; init; } = "";

    public CdMessageStyle Style { get; init; }

    public string? Icon { get; init; }

    public CdMessagePosition Position { get; init; }

    public bool AutoDismiss { get; init; }

    public TimeSpan Duration { get; init; }
}
