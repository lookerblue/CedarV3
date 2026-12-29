namespace CedarWeb.Client.Components.CdDataGrid;

/// <summary>
/// 网格排序变化事件参数。
/// Grid sort-changed event arguments.
/// </summary>
/// <param name="Field">服务端排序字段名。 / Server-side sort field name.</param>
/// <param name="Descending">是否降序。 / Whether the sort is descending.</param>
public sealed record CdGridSortChangedEventArgs(string? Field, bool Descending);
