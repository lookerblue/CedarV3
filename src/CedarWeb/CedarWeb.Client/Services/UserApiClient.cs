using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CedarWeb.Client.Models;

namespace CedarWeb.Client.Services;

public sealed class UserApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<PagedResult<UserListItemDto>> GetUsersAsync(
        string? filters,
        int page,
        int pageSize,
        string? sortBy = null,
        bool sortDesc = false,
        CancellationToken ct = default)
    {
        var url = new StringBuilder("api/users?page=").Append(page).Append("&pageSize=").Append(pageSize);
        if (!string.IsNullOrWhiteSpace(filters))
        {
            url.Append("&filters=").Append(Uri.EscapeDataString(filters));
        }
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            url.Append("&sortBy=").Append(Uri.EscapeDataString(sortBy));
            if (sortDesc)
            {
                url.Append("&sortDesc=true");
            }
        }

        using var response = await http.GetAsync(url.ToString(), ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<PagedResult<UserListItemDto>>(JsonOptions, ct)
            ?? new PagedResult<UserListItemDto>();
    }

    public async Task<UserDetailsDto> GetUserAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/users/{Uri.EscapeDataString(id)}", ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<UserDetailsDto>(JsonOptions, ct)
            ?? throw new ApiException("返回数据为空");
    }

    public async Task<UserDetailsDto> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("api/users", request, JsonOptions, ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<UserDetailsDto>(JsonOptions, ct)
            ?? throw new ApiException("返回数据为空");
    }

    public async Task<UserDetailsDto> UpdateUserAsync(string id, UpdateUserRequest request, CancellationToken ct = default)
    {
        using var response = await http.PutAsJsonAsync($"api/users/{Uri.EscapeDataString(id)}", request, JsonOptions, ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<UserDetailsDto>(JsonOptions, ct)
            ?? throw new ApiException("返回数据为空");
    }

    public async Task UpdateUserRolesAsync(string id, UpdateUserRolesRequest request, CancellationToken ct = default)
    {
        using var response = await http.PutAsJsonAsync($"api/users/{Uri.EscapeDataString(id)}/roles", request, JsonOptions, ct);
        await EnsureSuccessAsync(response, ct);
    }

    // 获取可管理的用户声明类型 / Gets manageable user claim types.
    public async Task<IReadOnlyList<UserClaimTypeDto>> GetUserClaimTypesAsync(CancellationToken ct = default)
    {
        using var response = await http.GetAsync("api/users/claim-types", ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<IReadOnlyList<UserClaimTypeDto>>(JsonOptions, ct)
            ?? Array.Empty<UserClaimTypeDto>();
    }

    // 更新用户声明 / Updates user claims.
    public async Task UpdateUserClaimsAsync(string id, UpdateUserClaimsRequest request, CancellationToken ct = default)
    {
        using var response = await http.PutAsJsonAsync($"api/users/{Uri.EscapeDataString(id)}/claims", request, JsonOptions, ct);
        await EnsureSuccessAsync(response, ct);
    }

    public async Task ResetPasswordAsync(string id, ResetPasswordRequest request, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync($"api/users/{Uri.EscapeDataString(id)}/password", request, JsonOptions, ct);
        await EnsureSuccessAsync(response, ct);
    }

    public async Task DeleteUserAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.DeleteAsync($"api/users/{Uri.EscapeDataString(id)}", ct);
        await EnsureSuccessAsync(response, ct);
    }

    public async Task BatchDeleteUsersAsync(IReadOnlyList<string> ids, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("api/users/batch-delete", ids, JsonOptions, ct);
        await EnsureSuccessAsync(response, ct);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        throw await BuildExceptionAsync(response, ct);
    }

    private static async Task<ApiException> BuildExceptionAsync(HttpResponseMessage response, CancellationToken ct)
    {
        string? message = null;
        var errors = new Dictionary<string, string[]>();

        try
        {
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                {
                    message = title.GetString();
                }
                else if (doc.RootElement.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
                {
                    message = msg.GetString();
                }
                else if (doc.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                {
                    message = detail.GetString();
                }

                if (doc.RootElement.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in errs.EnumerateObject())
                    {
                        var list = new List<string>();
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in prop.Value.EnumerateArray())
                            {
                                if (item.ValueKind == JsonValueKind.String)
                                {
                                    list.Add(item.GetString()!);
                                }
                            }
                        }
                        else if (prop.Value.ValueKind == JsonValueKind.String)
                        {
                            list.Add(prop.Value.GetString()!);
                        }

                        errors[prop.Name] = list.ToArray();
                    }
                }
            }
        }
        catch
        {
            // Ignore body parse failures; fall back to the generic message below.
        }

        var fallback = $"请求失败（HTTP {(int)response.StatusCode} {response.ReasonPhrase}）";
        return new ApiException(message ?? fallback, errors);
    }
}
