using System.Text.Json;

namespace CedarWeb.Client.Components.CdSearchPanel;

public static class CdSearchFilterSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string? Serialize(IReadOnlyList<CdSearchCondition> conditions)
    {
        var list = conditions
            .Select(c => new CdSearchFilterDto
            {
                Field = c.Field.Field,
                Op = CdSearchOperators.Code(c.Operator),
                Value = c.Value,
                Start = c.Range?.Start,
                End = c.Range?.End,
            })
            .ToList();

        return list.Count == 0
            ? null
            : JsonSerializer.Serialize(list, JsonOptions);
    }
}
