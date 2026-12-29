namespace CedarWeb.Client.Components.CdDataGrid;

/// <summary>
/// 网格排序变化事件参数。
/// Grid sort-changed event arguments.
/// </summary>
/// <param name="Field">服务端排序字段名。 / Server-side sort field name.</param>
/// <param name="Descending">是否降序。 / Whether the sort is descending.</param>
public sealed record CdGridSortChangedEventArgs(string? Field, bool Descending);

/// <summary>
/// 自定义列对话框使用的列元数据。
/// Column metadata used by the custom-columns dialog.
/// </summary>
/// <param name="Key">列稳定标识。 / Stable column identifier.</param>
/// <param name="Title">列显示名称。 / Column display title.</param>
/// <param name="Frozen">当前是否冻结。 / Whether the column is currently frozen.</param>
/// <param name="Locked">是否为系统固定列，不能取消冻结或移动。 / Whether this is a system-fixed column that cannot be unfrozen or moved.</param>
public sealed record CdGridColumnOption(
    string Key,
    string Title,
    bool Frozen = false,
    bool Locked = false);

/// <summary>
/// 自定义列对话框确认后的列布局结果。
/// Column layout result returned after the custom-columns dialog is confirmed.
/// </summary>
/// <param name="ColumnOrder">当前可见的普通非冻结列顺序。 / Visible regular non-frozen column order.</param>
/// <param name="FrozenColumnKeys">当前用户冻结的普通列顺序。 / Ordered regular column keys frozen by the user.</param>
public sealed record CdGridColumnLayout(
    IReadOnlyList<string> ColumnOrder,
    IReadOnlyList<string> FrozenColumnKeys);
