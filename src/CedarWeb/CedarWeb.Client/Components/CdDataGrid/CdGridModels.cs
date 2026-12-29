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
/// <param name="Frozen">是否冻结并锁定显示。 / Whether the column is frozen and locked on the left.</param>
public sealed record CdGridColumnOption(string Key, string Title, bool Frozen = false);
