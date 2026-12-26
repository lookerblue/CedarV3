using CedarWeb.Client.Components.CdDataGrid;
using CedarWeb.Client.Components.CdMessage;
using CedarWeb.Client.Components.CdSearchPanel;
using CedarWeb.Client.Models;
using CedarWeb.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CedarWeb.Client.Components.CdCrud;

public abstract class CdCrudListPageBase<TItem> : ComponentBase, IAsyncDisposable
{
    private const int LoadingDelayMs = 2000;
    private const string AdminListScriptPath = "./cd-admin-list.js";

    [Inject] protected IJSRuntime JS { get; set; } = default!;

    [Inject] protected CdMessageService Messages { get; set; } = default!;

    protected ElementReference RootRef;

    protected List<TItem> Items { get; private set; } = new();

    protected int TotalCount { get; private set; }

    protected bool Loading { get; private set; }

    protected string? Error { get; private set; }

    protected int CurrentPage { get; private set; } = 1;

    protected int PageSize { get; private set; } = 50;

    protected string? SortBy { get; private set; }

    protected bool SortDescending { get; private set; }

    protected string? Filters { get; private set; }

    protected IReadOnlyList<TItem> SelectedItems { get; private set; } = Array.Empty<TItem>();

    protected bool CreatingModal { get; private set; }

    protected string? EditingId { get; private set; }

    protected abstract string EntityName { get; }

    private DotNetObjectReference<CdCrudListPageBase<TItem>>? _jsRef;
    private IJSObjectReference? _jsModule;
    private bool _jsAttached;

    protected abstract Task<PagedResult<TItem>> LoadPageAsync(
        string? filters,
        int page,
        int pageSize,
        string? sortBy,
        bool sortDesc);

    protected abstract string GetItemId(TItem item);

    protected abstract Task BatchDeleteAsync(IReadOnlyList<string> ids);

    protected override async Task OnInitializedAsync()
    {
        _jsRef = DotNetObjectReference.Create(this);
        await LoadAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            _jsModule ??= await JS.InvokeAsync<IJSObjectReference>("import", AdminListScriptPath);
            await _jsModule.InvokeVoidAsync("attach", RootRef, _jsRef);
            _jsAttached = true;
        }
        catch
        {
            // Keep ordinary link navigation as the fallback when JS is unavailable.
        }
    }

    protected async Task LoadAsync()
    {
        Error = null;

        var loadTask = LoadDataAsync();
        var delayTask = Task.Delay(LoadingDelayMs);

        try
        {
            if (await Task.WhenAny(loadTask, delayTask) == delayTask)
            {
                Loading = true;
                StateHasChanged();
            }

            await loadTask;
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
            ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            Error = "加载失败：" + ex.Message;
            ShowError(Error);
        }
        finally
        {
            Loading = false;
        }
    }

    private async Task LoadDataAsync()
    {
        var result = await LoadPageAsync(Filters, CurrentPage, PageSize, SortBy, SortDescending);
        Items = result.Items.ToList();
        SelectedItems = Array.Empty<TItem>();
        TotalCount = result.TotalCount;
    }

    protected async Task OnSearchAsync(IReadOnlyList<CdSearchCondition> conditions)
    {
        Filters = CdSearchFilterSerializer.Serialize(conditions);
        CurrentPage = 1;
        await LoadAsync();
    }

    protected async Task OnPageChangedAsync(int page)
    {
        CurrentPage = page;
        await LoadAsync();
    }

    protected async Task OnPageSizeChangedAsync(int size)
    {
        PageSize = size;
        CurrentPage = 1;
        await LoadAsync();
    }

    protected async Task OnSortChangedAsync(CdGridSortChangedEventArgs e)
    {
        SortBy = e.Field;
        SortDescending = e.Descending;
        CurrentPage = 1;
        await LoadAsync();
    }

    protected void OnSelectedItemsChanged(IReadOnlyList<TItem> items)
    {
        SelectedItems = items;
        StateHasChanged();
    }

    protected void CloseEditModal()
    {
        EditingId = null;
    }

    protected void CloseCreateModal()
    {
        CreatingModal = false;
    }

    protected async Task CloseEditModalAndReloadAsync()
    {
        EditingId = null;
        await ReloadPreservingSelectionAsync();
    }

    protected async Task CloseCreateModalAndReloadAsync()
    {
        CreatingModal = false;
        await ReloadPreservingSelectionAsync();
    }

    protected async Task ReloadPreservingSelectionAsync()
    {
        var selectedIds = SelectedItems
            .Select(GetItemId)
            .ToHashSet(StringComparer.Ordinal);

        await LoadAsync();

        SelectedItems = Items
            .Where(item => selectedIds.Contains(GetItemId(item)))
            .ToList();
        StateHasChanged();
    }

    protected string BatchDeleteMessage => $"确定要删除选中的 {SelectedItems.Count} 个{EntityName}吗？此操作不可恢复。";

    protected void ShowBatchDeleteSelectionMessage()
    {
        Messages.Show(new CdMessageOptions
        {
            Text = $"请选择需要删除的{EntityName}",
            Style = CdMessageStyle.Warning,
            Icon = "bi bi-exclamation-triangle-fill",
        });
    }

    protected async Task DeleteSelectedAsync()
    {
        if (SelectedItems.Count == 0)
        {
            ShowBatchDeleteSelectionMessage();
            return;
        }

        var ids = SelectedItems.Select(GetItemId).ToList();
        var count = ids.Count;
        Error = null;

        try
        {
            await BatchDeleteAsync(ids);
            SelectedItems = Array.Empty<TItem>();
            await LoadAsync();
            Messages.Show(new CdMessageOptions
            {
                Text = $"已删除 {count} 个{EntityName}",
                Style = CdMessageStyle.Success,
                Icon = "bi bi-check-circle-fill",
            });
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
            ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            Error = "批量删除失败：" + ex.Message;
            ShowError(Error);
        }
    }

    private void ShowError(string text)
        => Messages.Show(text, CdMessageStyle.Danger, "bi bi-x-circle-fill", duration: TimeSpan.FromSeconds(3));

    [JSInvokable]
    public Task OpenModalFromLink(string action, string? id)
    {
        return InvokeAsync(() =>
        {
            if (string.Equals(action, "create", StringComparison.OrdinalIgnoreCase))
            {
                CreatingModal = true;
            }
            else if (string.Equals(action, "edit", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(id))
            {
                EditingId = id;
            }
            else
            {
                return;
            }

            StateHasChanged();
        });
    }

    [JSInvokable]
    public Task RefreshFromTabActivation() => InvokeAsync(LoadAsync);

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_jsAttached && _jsModule is not null)
            {
                await _jsModule.InvokeVoidAsync("detach", RootRef);
            }

            if (_jsModule is not null)
            {
                await _jsModule.DisposeAsync();
            }
        }
        catch
        {
            // The circuit may already be disconnected.
        }

        _jsRef?.Dispose();
    }
}
