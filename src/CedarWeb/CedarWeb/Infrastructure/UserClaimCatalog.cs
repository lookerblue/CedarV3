using System.Security.Claims;
using CedarWeb.Client.Models;
using Microsoft.Extensions.Configuration;

namespace CedarWeb.Infrastructure;

/// <summary>
/// 可管理的用户声明类型白名单。
/// Whitelist of manageable user claim types.
/// </summary>
public sealed class UserClaimCatalog
{
    // 高风险声明类型禁止作为可管理声明；即使配置中误加也会被忽略。
    // High-risk claim types are never manageable; they are ignored even if accidentally configured.
    private static readonly HashSet<string> ReservedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ClaimTypes.Role,
        "role",
        ClaimTypes.NameIdentifier,
        "sub",
        ClaimTypes.Name,
        "name",
        "unique_name",
        ClaimTypes.Email,
        "email",
        ClaimTypes.AuthenticationMethod,
        "amr",
        ClaimTypes.AuthenticationInstant,
        "auth_time",
        "security_stamp",
        "AspNet.Identity.SecurityStamp",
    };

    private readonly Dictionary<string, string> _labels;

    public UserClaimCatalog(IConfiguration configuration)
    {
        var configured = configuration.GetSection("UserClaims:Types").Get<List<UserClaimTypeOption>>()
            ?? new List<UserClaimTypeOption>();
        var labels = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in configured)
        {
            var type = item.Type?.Trim();
            if (string.IsNullOrWhiteSpace(type) || ReservedTypes.Contains(type) || labels.ContainsKey(type))
            {
                continue;
            }

            var label = item.Label?.Trim();
            labels[type] = string.IsNullOrWhiteSpace(label) ? type : label;
        }

        _labels = labels;
        Types = labels.Select(pair => new UserClaimTypeDto
        {
            Type = pair.Key,
            Label = pair.Value,
        }).ToList();
    }

    /// <summary>
    /// 当前允许管理的声明类型列表。
    /// Currently allowed claim types.
    /// </summary>
    public IReadOnlyList<UserClaimTypeDto> Types { get; }

    /// <summary>
    /// 判断声明类型是否允许管理。
    /// Determines whether a claim type is manageable.
    /// </summary>
    public bool IsManageable(string? type)
        => !string.IsNullOrWhiteSpace(type) && _labels.ContainsKey(type);

    /// <summary>
    /// 获取声明类型的显示名称，未知类型直接返回原始类型。
    /// Gets the claim type display label, falling back to the raw type for unknown types.
    /// </summary>
    public string GetLabel(string type)
        => _labels.TryGetValue(type, out var label) ? label : type;

    private sealed class UserClaimTypeOption
    {
        public string? Type { get; set; }
        public string? Label { get; set; }
    }
}
