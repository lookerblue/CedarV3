using CedarWeb.Client.Models;
using CedarWeb.Data;
using CedarWeb.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CedarWeb.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize(Roles = IdentitySeeder.AdministratorRole)]
public sealed class RolesController(RoleManager<IdentityRole> roleManager, ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<RoleAdminListItemDto>>> GetRoles(
        [FromQuery] string? filters,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDesc = false,
        [FromQuery] string? excludeRoleIds = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 1000);

        var query = db.Roles.AsNoTracking();
        query = ApplyFilters(query, filters);

        var excludedIds = (excludeRoleIds ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (excludedIds.Count > 0)
        {
            query = query.Where(r => !excludedIds.Contains(r.Id));
        }

        query = ApplySort(query, sortBy, sortDesc);

        var (roles, total) = await query.ToPageAsync(page, pageSize);
        var roleIds = roles.Select(r => r.Id).ToList();
        var countPairs = await db.UserRoles.AsNoTracking()
            .Where(ur => roleIds.Contains(ur.RoleId))
            .GroupBy(ur => ur.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToListAsync();
        var counts = countPairs.ToDictionary(x => x.RoleId, x => x.Count);

        var items = roles.Select(r => new RoleAdminListItemDto
        {
            Id = r.Id,
            Name = r.Name ?? "",
            UserCount = counts.TryGetValue(r.Id, out var count) ? count : 0,
        }).ToList();

        return Ok(new PagedResult<RoleAdminListItemDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        });
    }

    /// <summary>获取全部角色选项（用户编辑中的角色下拉/网格使用）。</summary>
    [HttpGet("options")]
    public async Task<ActionResult<IReadOnlyList<RoleItemDto>>> GetRoleOptions()
    {
        var roles = await db.Roles.AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RoleItemDto { Id = r.Id, Name = r.Name ?? "" })
            .ToListAsync();
        return Ok(roles);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<RoleDetailsDto>> GetRole(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        return role is null ? NotFound() : Ok(await ToDetailsDto(role));
    }

    [HttpGet("{id}/users")]
    public async Task<ActionResult<RoleUsersDto>> GetRoleUsers(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
        {
            return NotFound();
        }

        var users = await (
            from ur in db.UserRoles.AsNoTracking()
            join u in db.Users.AsNoTracking() on ur.UserId equals u.Id
            where ur.RoleId == role.Id
            orderby u.UserName
            select new RoleUserDto
            {
                Id = u.Id,
                UserName = u.UserName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
            }
        ).ToListAsync();

        return Ok(new RoleUsersDto
        {
            UserIds = users.Select(user => user.Id).ToList(),
            Users = users,
        });
    }

    [HttpPut("{id}/users")]
    public async Task<ActionResult<RoleDetailsDto>> UpdateRoleUsers(string id, UpdateRoleUsersRequest request)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
        {
            return NotFound();
        }

        var targetIds = (request.UserIds ?? Array.Empty<string>())
            .Where(userId => !string.IsNullOrWhiteSpace(userId))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (targetIds.Count == 0 &&
            string.Equals(role.Name, IdentitySeeder.AdministratorRole, StringComparison.Ordinal))
        {
            return BadRequest(new ApiErrorResult { Message = "不能移除最后一个管理员" });
        }

        var existingUserIds = await db.Users.AsNoTracking()
            .Where(user => targetIds.Contains(user.Id))
            .Select(user => user.Id)
            .ToListAsync();
        var missingUserIds = targetIds.Except(existingUserIds, StringComparer.Ordinal).ToList();
        if (missingUserIds.Count > 0)
        {
            return BadRequest(new ApiErrorResult
            {
                Message = "不存在的用户：" + string.Join("、", missingUserIds),
            });
        }

        var currentIds = await db.UserRoles.AsNoTracking()
            .Where(ur => ur.RoleId == role.Id)
            .Select(ur => ur.UserId)
            .ToListAsync();
        var toAdd = targetIds.Except(currentIds, StringComparer.Ordinal).ToList();
        var toRemove = currentIds.Except(targetIds, StringComparer.Ordinal).ToList();

        if (toAdd.Count > 0 || toRemove.Count > 0)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                if (toRemove.Count > 0)
                {
                    var rows = await db.UserRoles
                        .Where(ur => ur.RoleId == role.Id && toRemove.Contains(ur.UserId))
                        .ToListAsync();
                    db.UserRoles.RemoveRange(rows);
                }

                foreach (var userId in toAdd)
                {
                    db.UserRoles.Add(new IdentityUserRole<string>
                    {
                        UserId = userId,
                        RoleId = role.Id,
                    });
                }

                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        return Ok(await ToDetailsDto(role));
    }

    [HttpPost]
    public async Task<ActionResult<RoleDetailsDto>> Create(CreateRoleRequest request)
    {
        var name = (request.Name ?? "").Trim();
        if (string.IsNullOrEmpty(name))
        {
            return BadRequest(new ApiErrorResult { Message = "请输入角色名" });
        }

        var role = new IdentityRole(name);
        var result = await roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            return IdentityError(result);
        }

        return CreatedAtAction(nameof(GetRole), new { id = role.Id }, await ToDetailsDto(role));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<RoleDetailsDto>> Update(string id, UpdateRoleRequest request)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
        {
            return NotFound();
        }

        var name = (request.Name ?? "").Trim();
        if (string.IsNullOrEmpty(name))
        {
            return BadRequest(new ApiErrorResult { Message = "请输入角色名" });
        }

        if (!string.Equals(role.Name, name, StringComparison.Ordinal))
        {
            if (string.Equals(role.Name, IdentitySeeder.AdministratorRole, StringComparison.Ordinal))
            {
                return BadRequest(new ApiErrorResult { Message = "不能重命名 Administrator 角色" });
            }

            role.Name = name;
            var result = await roleManager.UpdateAsync(role);
            if (!result.Succeeded)
            {
                return IdentityError(result);
            }
        }

        return Ok(await ToDetailsDto(role));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
        {
            return NotFound();
        }

        if (string.Equals(role.Name, IdentitySeeder.AdministratorRole, StringComparison.Ordinal))
        {
            return BadRequest(new ApiErrorResult { Message = "不能删除 Administrator 角色" });
        }

        var userCount = await db.UserRoles.CountAsync(ur => ur.RoleId == role.Id);
        if (userCount > 0)
        {
            return BadRequest(new ApiErrorResult
            {
                Message = $"角色「{role.Name}」仍有 {userCount} 个用户使用，不能删除",
            });
        }

        var result = await roleManager.DeleteAsync(role);
        if (!result.Succeeded)
        {
            return IdentityError(result);
        }

        return NoContent();
    }

    [HttpPost("batch-delete")]
    public async Task<IActionResult> BatchDelete([FromBody] List<string> ids)
    {
        var targetIds = ids
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        if (targetIds.Count == 0)
        {
            return BadRequest(new ApiErrorResult { Message = "请选择要删除的角色" });
        }

        var roles = await db.Roles
            .Where(r => targetIds.Contains(r.Id))
            .ToListAsync();

        var roleIds = roles.Select(r => r.Id).ToList();
        var counts = await db.UserRoles.AsNoTracking()
            .Where(ur => roleIds.Contains(ur.RoleId))
            .GroupBy(ur => ur.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleId, x => x.Count);

        var errors = new List<string>();

        foreach (var missingId in targetIds.Except(roleIds))
        {
            errors.Add($"角色 {missingId} 不存在");
        }

        foreach (var role in roles)
        {
            if (string.Equals(role.Name, IdentitySeeder.AdministratorRole, StringComparison.Ordinal))
            {
                errors.Add("不能删除 Administrator 角色");
                continue;
            }

            if (counts.TryGetValue(role.Id, out var userCount) && userCount > 0)
            {
                errors.Add($"角色「{role.Name}」仍有 {userCount} 个用户使用，不能删除");
            }
        }

        if (errors.Count > 0)
        {
            return BadRequest(new ApiErrorResult { Message = string.Join("；", errors) });
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            foreach (var role in roles)
            {
                var result = await roleManager.DeleteAsync(role);
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new ApiErrorResult
                    {
                        Message = "批量删除失败：" + string.Join("；", result.Errors.Select(e => e.Description)),
                    });
                }
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return Ok(new { deletedCount = roles.Count });
    }

    private static IQueryable<IdentityRole> ApplyFilters(IQueryable<IdentityRole> query, string? filters)
    {
        foreach (var f in CdQueryableExtensions.ParseSearchFilters(filters))
        {
            var field = f.Field?.ToLowerInvariant() ?? "";
            var op = f.Op?.ToLowerInvariant() ?? "";
            query = field switch
            {
                "name" => query.ApplyStringFilter(r => r.Name, op, f.Value),
                "id" => query.ApplyStringFilter(r => r.Id, op, f.Value),
                _ => query,
            };
        }

        return query;
    }

    private static IQueryable<IdentityRole> ApplySort(
        IQueryable<IdentityRole> query,
        string? sortBy,
        bool sortDesc)
        => sortBy?.ToLowerInvariant() switch
        {
            "id" => sortDesc ? query.OrderByDescending(r => r.Id) : query.OrderBy(r => r.Id),
            _ => sortDesc ? query.OrderByDescending(r => r.Name) : query.OrderBy(r => r.Name),
        };

    private async Task<RoleDetailsDto> ToDetailsDto(IdentityRole role) => new()
    {
        Id = role.Id,
        Name = role.Name ?? "",
        UserCount = await db.UserRoles.CountAsync(ur => ur.RoleId == role.Id),
    };

    private ActionResult IdentityError(IdentityResult result)
    {
        var errors = result.Errors
            .GroupBy(e => e.Code)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

        return BadRequest(new ApiErrorResult
        {
            Message = "操作失败：" + string.Join("；", result.Errors.Select(e => e.Description)),
            Errors = errors,
        });
    }
}
