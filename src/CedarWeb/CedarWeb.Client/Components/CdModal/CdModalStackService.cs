namespace CedarWeb.Client.Components.CdModal;

/// <summary>
/// Tracks open modal instances, assigns their z-index levels, and identifies
/// the current top-most modal. Z-index levels are tied to open order, not DOM order.
/// </summary>
public sealed class CdModalStackService
{
    private readonly List<int> _levels = new();
    private int _nextLevel;

    public event Action? Changed;

    public int Register()
    {
        if (_levels.Count == 0)
        {
            _nextLevel = 0;
        }

        var level = _nextLevel++;
        _levels.Add(level);
        Changed?.Invoke();
        return level;
    }

    public void Unregister(int level)
    {
        if (!_levels.Remove(level))
        {
            return;
        }

        if (_levels.Count == 0)
        {
            _nextLevel = 0;
        }

        Changed?.Invoke();
    }

    public bool IsTop(int level)
        => _levels.Count > 0 && _levels[^1] == level;
}
