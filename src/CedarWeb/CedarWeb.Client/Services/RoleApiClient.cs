using System.Net.Http.Json;
using System.Text;
using CedarWeb.Client.Models;

namespace CedarWeb.Client.Services;

public sealed class RoleApiClient(HttpClient http) : ApiClientBase(http)
{
    public async Task<PagedResult<RoleAdminListItemDto>> GetRolesAsync(
        string? filters,
        int page,
        int pageSize,
        string? sortBy = null,
        bool sortDesc = false,
        IReadOnlyCollection<string>? excludeRoleIds = null,
        CancellationToken ct = default)
    {
        var url = new StringBuilder("api/roles?page=").Append(page).Append("&pageSize=").Append(pageSize);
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
        if (excludeRoleIds is { Count: > 0 })
        {
            url.Append("&excludeRoleIds=").Append(Uri.EscapeDataString(string.Join(",", excludeRoleIds)));
        }

        using var response = await Http.GetAsync(url.ToString(), ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<PagedResult<RoleAdminListItemDto>>(JsonOptions, ct)
            ?? new PagedResult<RoleAdminListItemDto>();
    }

    public async Task<IReadOnlyList<RoleItemDto>> GetRoleOptionsAsync(CancellationToken ct = default)
    {
        using var response = await Http.GetAsync("api/roles/options", ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<List<RoleItemDto>>(JsonOptions, ct)
            ?? new List<RoleItemDto>();
    }

    public async Task<RoleDetailsDto> GetRoleAsync(string id, CancellationToken ct = default)
    {
        using var response = await Http.GetAsync($"api/roles/{Uri.EscapeDataString(id)}", ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<RoleDetailsDto>(JsonOptions, ct)
            ?? throw new ApiException("返回数据为空");
    }

    public async Task<IReadOnlyList<string>> GetRoleUserIdsAsync(string id, CancellationToken ct = default)
    {
        using var response = await Http.GetAsync($"api/roles/{Uri.EscapeDataString(id)}/users", ct);
        await EnsureSuccessAsync(response, ct);
        var dto = await response.Content.ReadFromJsonAsync<RoleUsersDto>(JsonOptions, ct);
        return dto?.UserIds ?? Array.Empty<string>();
    }

    public async Task<RoleUsersDto> GetRoleUsersAsync(string id, CancellationToken ct = default)
    {
        using var response = await Http.GetAsync($"api/roles/{Uri.EscapeDataString(id)}/users", ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<RoleUsersDto>(JsonOptions, ct)
            ?? new RoleUsersDto();
    }

    public async Task<RoleDetailsDto> CreateRoleAsync(CreateRoleRequest request, CancellationToken ct = default)
    {
        using var response = await Http.PostAsJsonAsync("api/roles", request, JsonOptions, ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<RoleDetailsDto>(JsonOptions, ct)
            ?? throw new ApiException("返回数据为空");
    }

    public async Task<RoleDetailsDto> UpdateRoleAsync(string id, UpdateRoleRequest request, CancellationToken ct = default)
    {
        using var response = await Http.PutAsJsonAsync($"api/roles/{Uri.EscapeDataString(id)}", request, JsonOptions, ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<RoleDetailsDto>(JsonOptions, ct)
            ?? throw new ApiException("返回数据为空");
    }

    public async Task DeleteRoleAsync(string id, CancellationToken ct = default)
    {
        using var response = await Http.DeleteAsync($"api/roles/{Uri.EscapeDataString(id)}", ct);
        await EnsureSuccessAsync(response, ct);
    }

    public async Task<RoleDetailsDto> UpdateRoleUsersAsync(
        string id,
        IReadOnlyList<string> userIds,
        CancellationToken ct = default)
    {
        using var response = await Http.PutAsJsonAsync(
            $"api/roles/{Uri.EscapeDataString(id)}/users",
            new UpdateRoleUsersRequest { UserIds = userIds },
            JsonOptions,
            ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<RoleDetailsDto>(JsonOptions, ct)
            ?? throw new ApiException("返回数据为空");
    }

    public async Task BatchDeleteRolesAsync(IReadOnlyList<string> ids, CancellationToken ct = default)
    {
        using var response = await Http.PostAsJsonAsync("api/roles/batch-delete", ids, JsonOptions, ct);
        await EnsureSuccessAsync(response, ct);
    }
}
