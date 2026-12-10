namespace CedarWeb.Client.Components.CdSearchPanel;

public enum CdSearchFieldType
{
    String,
    Int,
    Bool,
    NullableBool,
    DateTime,
    Decimal,
    Guid,
    Enum,
}

public enum CdSearchOperator
{
    Eq,           // 等于（string/int/decimal/guid/enum）
    Contains,     // 包含（string）
    NotEq,        // 不等于（string/guid/enum）
    NotContains,  // 不包含（string）
    Gt,           // 大于（int/decimal）
    Lt,           // 小于（int/decimal）
    Gte,          // 大于等于（int/decimal）
    Lte,          // 小于等于（int/decimal）
    IsTrue,       // 是（bool）
    IsFalse,      // 否（bool）
    IsNull,       // 空（bool/enum）
    Before,       // 早于（datetime）
    After,        // 晚于（datetime）
    Between,      // 范围（datetime）
}

public sealed record CdSearchOption(string Value, string Label);

public sealed record CdSearchField(
    string Label,
    string Field,
    CdSearchFieldType Type,
    IReadOnlyList<CdSearchOption>? Options = null);

public sealed class CdDateRange
{
    public string? Start { get; set; }
    public string? End { get; set; }
}

public sealed class CdSearchCondition
{
    public CdSearchField Field { get; set; } = default!;
    public CdSearchOperator Operator { get; set; }
    public string? Value { get; set; }
    public CdDateRange? Range { get; set; }
}

/// <summary>条件序列化后发送到服务端的过滤描述。</summary>
public sealed class CdSearchFilterDto
{
    public string Field { get; set; } = "";
    public string Op { get; set; } = "";
    public string? Value { get; set; }
    public string? Start { get; set; }
    public string? End { get; set; }
}

public static class CdSearchOperators
{
    public static IReadOnlyList<CdSearchOperator> For(CdSearchFieldType type) => type switch
    {
        CdSearchFieldType.String => new[]
        {
            CdSearchOperator.Eq, CdSearchOperator.Contains, CdSearchOperator.NotEq, CdSearchOperator.NotContains,
        },
        CdSearchFieldType.Int or CdSearchFieldType.Decimal => new[]
        {
            CdSearchOperator.Gt, CdSearchOperator.Lt, CdSearchOperator.Eq, CdSearchOperator.Gte, CdSearchOperator.Lte,
        },
        CdSearchFieldType.Bool => new[] { CdSearchOperator.IsTrue, CdSearchOperator.IsFalse },
        CdSearchFieldType.NullableBool => new[] { CdSearchOperator.IsTrue, CdSearchOperator.IsFalse, CdSearchOperator.IsNull },
        CdSearchFieldType.DateTime => new[] { CdSearchOperator.Between, CdSearchOperator.Before, CdSearchOperator.After },
        CdSearchFieldType.Guid => new[] { CdSearchOperator.Eq, CdSearchOperator.NotEq },
        CdSearchFieldType.Enum => new[] { CdSearchOperator.Eq, CdSearchOperator.NotEq, CdSearchOperator.IsNull },
        _ => Array.Empty<CdSearchOperator>(),
    };

    public static CdSearchOperator Default(CdSearchFieldType type)
        => type == CdSearchFieldType.String ? CdSearchOperator.Contains : For(type).FirstOrDefault();

    public static string Label(CdSearchOperator op) => op switch
    {
        CdSearchOperator.Eq => "等于",
        CdSearchOperator.Contains => "包含",
        CdSearchOperator.NotEq => "不等于",
        CdSearchOperator.NotContains => "不包含",
        CdSearchOperator.Gt => "大于",
        CdSearchOperator.Lt => "小于",
        CdSearchOperator.Gte => "大于等于",
        CdSearchOperator.Lte => "小于等于",
        CdSearchOperator.IsTrue => "是",
        CdSearchOperator.IsFalse => "否",
        CdSearchOperator.IsNull => "空",
        CdSearchOperator.Before => "早于",
        CdSearchOperator.After => "晚于",
        CdSearchOperator.Between => "范围",
        _ => op.ToString(),
    };

    public static string Code(CdSearchOperator op) => op switch
    {
        CdSearchOperator.Eq => "eq",
        CdSearchOperator.Contains => "contains",
        CdSearchOperator.NotEq => "noteq",
        CdSearchOperator.NotContains => "notcontains",
        CdSearchOperator.Gt => "gt",
        CdSearchOperator.Lt => "lt",
        CdSearchOperator.Gte => "gte",
        CdSearchOperator.Lte => "lte",
        CdSearchOperator.IsTrue => "istrue",
        CdSearchOperator.IsFalse => "isfalse",
        CdSearchOperator.IsNull => "isnull",
        CdSearchOperator.Before => "before",
        CdSearchOperator.After => "after",
        CdSearchOperator.Between => "between",
        _ => op.ToString().ToLowerInvariant(),
    };
}
