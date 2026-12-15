using System.Linq.Expressions;
using System.Text.Json;
using CedarWeb.Client.Components.CdSearchPanel;
using CedarWeb.Client.Models;
using CedarWeb.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CedarWeb.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = IdentitySeeder.AdministratorRole)]
public sealed class UsersController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, ApplicationDbContext db) : ControllerBase
{
    /// <summary>分页查询用户列表，支持结构化过滤与排序。</summary>
    /// <param name="filters">过滤条件 JSON（CdSearchFilterDto 数组）。</param>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="sortBy">排序字段名。</param>
    /// <param name="sortDesc">是否降序。</param>
    [HttpGet]
    public async Task<ActionResult<PagedResult<UserListItemDto>>> GetUsers(
        [FromQuery] string? filters,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDesc = false)
    {
        //Thread.Sleep(5000); // 模拟延迟，方便前端测试 loading 效果

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 1000);

        var query = userManager.Users.AsNoTracking();
        query = ApplyFilters(query, filters);

        query = ApplySort(query, sortBy, sortDesc);

        var total = await query.CountAsync();
        var users = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // 一次性查询当前页所有用户的角色，避免每个用户各查一次数据库（N+1）。
        var userIds = users.Select(u => u.Id).ToList();
        var rolePairs = await (
            from ur in db.UserRoles.AsNoTracking()
            join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where userIds.Contains(ur.UserId)
            select new { ur.UserId, r.Name }
        ).ToListAsync();

        var rolesMap = rolePairs
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Name ?? "").ToArray());

        var items = new List<UserListItemDto>(users.Count);
        foreach (var u in users)
        {
            rolesMap.TryGetValue(u.Id, out var roles);
            items.Add(new UserListItemDto
            {
                Id = u.Id,
                UserName = u.UserName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
                EmailConfirmed = u.EmailConfirmed,
                LockoutEnabled = u.LockoutEnabled,
                LockoutEnd = u.LockoutEnd,
                Roles = roles ?? Array.Empty<string>(),
            });
        }

        return Ok(new PagedResult<UserListItemDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        });
    }

    /// <summary>获取所有角色。</summary>
    [HttpGet("roles")]
    public async Task<ActionResult<IReadOnlyList<RoleItemDto>>> GetRoles()
    {
        var roles = await db.Roles.AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RoleItemDto { Id = r.Id, Name = r.Name ?? "" })
            .ToListAsync();
        return Ok(roles);
    }

    /// <summary>根据 ID 获取单个用户。</summary>
    /// <param name="id">用户 ID。</param>
    [HttpGet("{id}")]
    public async Task<ActionResult<UserDetailsDto>> GetUser(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        return user is null ? NotFound() : Ok(await ToDto(user));
    }

    /// <summary>新建用户。</summary>
    /// <param name="request">新建用户请求。</param>
    [HttpPost]
    public async Task<ActionResult<UserDetailsDto>> Create(CreateUserRequest request)
    {
        var requestedRoles = (request.Roles ?? Array.Empty<string>())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (requestedRoles.Count > 0)
        {
            var allRoles = await db.Roles.AsNoTracking()
                .Where(r => r.Name != null)
                .Select(r => r.Name!)
                .ToListAsync();

            var invalid = requestedRoles.Where(r => !allRoles.Contains(r, StringComparer.Ordinal)).ToList();
            if (invalid.Count > 0)
            {
                return BadRequest(new ApiErrorResult { Message = "不存在的角色：" + string.Join("、", invalid) });
            }
        }

        var user = new ApplicationUser
        {
            UserName = request.UserName,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            EmailConfirmed = request.EmailConfirmed,
            LockoutEnabled = request.LockoutEnabled,
        };

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            IdentityResult result;
            if (!string.IsNullOrEmpty(request.Password))
            {
                result = await userManager.CreateAsync(user, request.Password);
            }
            else
            {
                result = await userManager.CreateAsync(user);
            }

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                return IdentityError(result);
            }

            if (requestedRoles.Count > 0)
            {
                var add = await userManager.AddToRolesAsync(user, requestedRoles);
                if (!add.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return IdentityError(add);
                }
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, await ToDto(user));
    }

    /// <summary>更新用户角色。</summary>
    /// <param name="id">用户 ID。</param>
    /// <param name="request">目标角色名集合。</param>
    [HttpPut("{id}/roles")]
    public async Task<ActionResult<UserDetailsDto>> UpdateRoles(string id, UpdateUserRolesRequest request)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var requested = (request.Roles ?? Array.Empty<string>())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var allRoles = await db.Roles.AsNoTracking()
            .Where(r => r.Name != null)
            .Select(r => r.Name!)
            .ToListAsync();

        var invalid = requested.Where(r => !allRoles.Contains(r, StringComparer.Ordinal)).ToList();
        if (invalid.Count > 0)
        {
            return BadRequest(new ApiErrorResult { Message = "不存在的角色：" + string.Join("、", invalid) });
        }

        var current = (await userManager.GetRolesAsync(user)).ToList();
        var toRemove = current.Except(requested, StringComparer.Ordinal).ToList();
        var toAdd = requested.Except(current, StringComparer.Ordinal).ToList();

        if (toRemove.Count == 0 && toAdd.Count == 0)
        {
            return Ok(await ToDto(user));
        }

        if (toRemove.Contains(IdentitySeeder.AdministratorRole, StringComparer.Ordinal))
        {
            var admins = await userManager.GetUsersInRoleAsync(IdentitySeeder.AdministratorRole);
            if (admins.Count <= 1)
            {
                return BadRequest(new ApiErrorResult { Message = "不能移除最后一个管理员" });
            }
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            if (toRemove.Count > 0)
            {
                var remove = await userManager.RemoveFromRolesAsync(user, toRemove);
                if (!remove.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return IdentityError(remove);
                }
            }

            if (toAdd.Count > 0)
            {
                var add = await userManager.AddToRolesAsync(user, toAdd);
                if (!add.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return IdentityError(add);
                }
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return Ok(await ToDto(user));
    }

    /// <summary>更新用户基本信息。</summary>
    /// <param name="id">用户 ID。</param>
    /// <param name="request">更新请求。</param>
    [HttpPut("{id}")]
    public async Task<ActionResult<UserDetailsDto>> Update(string id, UpdateUserRequest request)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (!string.Equals(user.UserName, request.UserName, StringComparison.Ordinal))
        {
            var setUserName = await userManager.SetUserNameAsync(user, request.UserName);
            if (!setUserName.Succeeded)
            {
                return IdentityError(setUserName);
            }
        }

        if (!string.Equals(user.Email, request.Email, StringComparison.Ordinal))
        {
            var setEmail = await userManager.SetEmailAsync(user, request.Email);
            if (!setEmail.Succeeded)
            {
                return IdentityError(setEmail);
            }
        }

        if (!string.Equals(user.PhoneNumber, request.PhoneNumber, StringComparison.Ordinal))
        {
            var setPhone = await userManager.SetPhoneNumberAsync(user, request.PhoneNumber);
            if (!setPhone.Succeeded)
            {
                return IdentityError(setPhone);
            }
        }

        user.EmailConfirmed = request.EmailConfirmed;
        user.LockoutEnabled = request.LockoutEnabled;

        var update = await userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            return IdentityError(update);
        }

        return Ok(await ToDto(user));
    }

    /// <summary>重置用户密码。</summary>
    /// <param name="id">用户 ID。</param>
    /// <param name="request">包含新密码的请求。</param>
    [HttpPost("{id}/password")]
    public async Task<IActionResult> ResetPassword(string id, ResetPasswordRequest request)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var remove = await userManager.RemovePasswordAsync(user);
        if (!remove.Succeeded && remove.Errors.All(e => e.Code != "UserHasNoPassword"))
        {
            return IdentityError(remove);
        }

        var add = await userManager.AddPasswordAsync(user, request.NewPassword);
        if (!add.Succeeded)
        {
            return IdentityError(add);
        }

        return NoContent();
    }

    /// <summary>删除用户（禁止删除当前登录账户与最后一个管理员）。</summary>
    /// <param name="id">用户 ID。</param>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        if (id == userManager.GetUserId(User))
        {
            return BadRequest(new ApiErrorResult { Message = "不能删除当前登录的账户" });
        }

        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (await userManager.IsInRoleAsync(user, IdentitySeeder.AdministratorRole))
        {
            var admins = await userManager.GetUsersInRoleAsync(IdentitySeeder.AdministratorRole);
            if (admins.Count <= 1)
            {
                return BadRequest(new ApiErrorResult { Message = "不能删除最后一个管理员" });
            }
        }

        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            return IdentityError(result);
        }

        return NoContent();
    }

    /// <summary>生成 200 条测试用户数据（供用户管理页测试使用）。</summary>
    [HttpPost("test-data")]
    public async Task<IActionResult> AddTestData()
    {
        const int count = 200;
        var batch = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var created = 0;

        if (!await roleManager.RoleExistsAsync(IdentitySeeder.UserRole))
        {
            await roleManager.CreateAsync(new IdentityRole(IdentitySeeder.UserRole));
        }

        var random = new Random();
        for (var i = 1; i <= count; i++)
        {
            var email = $"demo{batch}_{i:D3}@example.com";
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = random.Next(4) != 0,
                PhoneNumber = $"138{random.Next(0, 100000000):D8}",
            };

            var result = await userManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                continue;
            }

            if (i % 100 == 0)
            {
                await userManager.AddToRoleAsync(user, IdentitySeeder.AdministratorRole);
                await userManager.AddToRoleAsync(user, IdentitySeeder.UserRole);
            }
            else if (i % 50 == 0)
            {
                await userManager.AddToRoleAsync(user, IdentitySeeder.UserRole);
            }

            created++;
        }

        return Ok(new { createdCount = created });
    }

    /// <summary>批量删除用户（事务保证原子性，全部成功或全部回滚）。</summary>
    /// <param name="ids">要删除的用户 ID 集合。</param>
    [HttpPost("batch-delete")]
    public async Task<IActionResult> BatchDelete([FromBody] List<string> ids)
    {
        var targetIds = ids
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        if (targetIds.Count == 0)
        {
            return BadRequest(new ApiErrorResult { Message = "请选择要删除的用户" });
        }

        // 预校验：先收集全部错误，校验失败则一条都不删。
        var currentUserId = userManager.GetUserId(User);
        var allAdmins = await userManager.GetUsersInRoleAsync(IdentitySeeder.AdministratorRole);
        var adminIds = allAdmins.Select(a => a.Id).ToHashSet();

        var usersToDelete = new List<ApplicationUser>();
        var errors = new List<string>();

        foreach (var id in targetIds)
        {
            if (id == currentUserId)
            {
                errors.Add("不能删除当前登录的账户");
                continue;
            }

            var user = await userManager.FindByIdAsync(id);
            if (user is null)
            {
                errors.Add($"用户 {id} 不存在");
                continue;
            }

            usersToDelete.Add(user);
        }

        // 最后一个管理员规则：不能删光所有管理员。
        var adminsToDelete = usersToDelete.Count(u => adminIds.Contains(u.Id));
        if (adminsToDelete > 0 && adminsToDelete >= allAdmins.Count)
        {
            errors.Add("不能删除最后一个管理员");
        }

        if (errors.Count > 0)
        {
            return BadRequest(new ApiErrorResult { Message = string.Join("；", errors) });
        }

        // 事务内逐条删除，任一失败整体回滚。
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            foreach (var user in usersToDelete)
            {
                var result = await userManager.DeleteAsync(user);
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

        return Ok(new { deletedCount = usersToDelete.Count });
    }

    private static readonly JsonSerializerOptions FilterJsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>把 filters JSON 反序列化为过滤条件并逐条应用到查询。</summary>
    private static IQueryable<ApplicationUser> ApplyFilters(IQueryable<ApplicationUser> query, string? filters)
    {
        if (string.IsNullOrWhiteSpace(filters))
        {
            return query;
        }

        List<CdSearchFilterDto>? list;
        try
        {
            list = JsonSerializer.Deserialize<List<CdSearchFilterDto>>(filters, FilterJsonOptions);
        }
        catch
        {
            return query;
        }

        if (list is null)
        {
            return query;
        }

        foreach (var f in list)
        {
            query = ApplyFilter(query, f);
        }
        return query;
    }

    /// <summary>按字段名分发到对应类型的过滤逻辑。</summary>
    private static IQueryable<ApplicationUser> ApplyFilter(IQueryable<ApplicationUser> query, CdSearchFilterDto f)
    {
        var field = f.Field?.ToLowerInvariant() ?? "";
        var op = f.Op?.ToLowerInvariant() ?? "";

        return field switch
        {
            "username" => ApplyString(query, u => u.UserName, op, f.Value),
            "email" => ApplyString(query, u => u.Email, op, f.Value),
            "phonenumber" => ApplyString(query, u => u.PhoneNumber, op, f.Value),
            "id" => ApplyString(query, u => u.Id, op, f.Value),
            "emailconfirmed" => ApplyBool(query, u => u.EmailConfirmed, op),
            "lockoutenabled" => ApplyBool(query, u => u.LockoutEnabled, op),
            "lockoutend" => ApplyDate(query, op, f.Value, f.Start, f.End),
            _ => query,
        };
    }

    /// <summary>对字符串字段应用包含/等于/不等于等过滤。</summary>
    private static IQueryable<ApplicationUser> ApplyString(
        IQueryable<ApplicationUser> query,
        Expression<Func<ApplicationUser, string?>> selector,
        string op,
        string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return query;
        }

        var containsMethod = typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!;
        var param = selector.Parameters[0];
        var prop = selector.Body;
        var coalesced = Expression.Coalesce(prop, Expression.Constant(string.Empty, typeof(string)));
        var contains = Expression.Call(coalesced, containsMethod, Expression.Constant(value, typeof(string)));

        Expression<Func<ApplicationUser, bool>>? predicate = op switch
        {
            "contains" => Expression.Lambda<Func<ApplicationUser, bool>>(contains, param),
            "notcontains" => Expression.Lambda<Func<ApplicationUser, bool>>(Expression.Not(contains), param),
            "eq" => Expression.Lambda<Func<ApplicationUser, bool>>(
                Expression.Equal(prop, Expression.Constant(value, typeof(string))), param),
            "noteq" => Expression.Lambda<Func<ApplicationUser, bool>>(
                Expression.NotEqual(prop, Expression.Constant(value, typeof(string))), param),
            _ => null,
        };

        return predicate is null ? query : query.Where(predicate);
    }

    /// <summary>对布尔字段应用“是/否”过滤。</summary>
    private static IQueryable<ApplicationUser> ApplyBool(
        IQueryable<ApplicationUser> query,
        Expression<Func<ApplicationUser, bool>> selector,
        string op)
    {
        var param = selector.Parameters[0];
        var prop = selector.Body;

        Expression<Func<ApplicationUser, bool>>? predicate = op switch
        {
            "istrue" => Expression.Lambda<Func<ApplicationUser, bool>>(prop, param),
            "isfalse" => Expression.Lambda<Func<ApplicationUser, bool>>(Expression.Not(prop), param),
            _ => null,
        };

        return predicate is null ? query : query.Where(predicate);
    }

    /// <summary>对锁定结束时间字段应用“早于/晚于/范围”过滤。</summary>
    private static IQueryable<ApplicationUser> ApplyDate(
        IQueryable<ApplicationUser> query,
        string op,
        string? value,
        string? start,
        string? end)
    {
        if (op == "before" && DateOnly.TryParse(value, out var before))
        {
            var t = new DateTimeOffset(before.ToDateTime(TimeOnly.MinValue));
            return query.Where(u => u.LockoutEnd != null && u.LockoutEnd < t);
        }
        if (op == "after" && DateOnly.TryParse(value, out var after))
        {
            var t = new DateTimeOffset(after.ToDateTime(TimeOnly.MinValue));
            return query.Where(u => u.LockoutEnd != null && u.LockoutEnd > t);
        }
        if (op == "between" && DateOnly.TryParse(start, out var from) && DateOnly.TryParse(end, out var to))
        {
            var st = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue));
            var et = new DateTimeOffset(to.ToDateTime(TimeOnly.MinValue));
            return query.Where(u => u.LockoutEnd != null && u.LockoutEnd >= st && u.LockoutEnd <= et);
        }
        return query;
    }

    /// <summary>按字段名应用排序。</summary>
    private static IQueryable<ApplicationUser> ApplySort(IQueryable<ApplicationUser> query, string? sortBy, bool sortDesc)
        => sortBy?.ToLowerInvariant() switch
        {
            "email" => sortDesc ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
            "phonenumber" => sortDesc ? query.OrderByDescending(u => u.PhoneNumber) : query.OrderBy(u => u.PhoneNumber),
            "id" => sortDesc ? query.OrderByDescending(u => u.Id) : query.OrderBy(u => u.Id),
            "emailconfirmed" => sortDesc ? query.OrderByDescending(u => u.EmailConfirmed) : query.OrderBy(u => u.EmailConfirmed),
            "lockoutenabled" => sortDesc ? query.OrderByDescending(u => u.LockoutEnabled) : query.OrderBy(u => u.LockoutEnabled),
            _ => sortDesc ? query.OrderByDescending(u => u.UserName) : query.OrderBy(u => u.UserName),
        };

    /// <summary>把用户实体转换为用户详情 DTO。</summary>
    private async Task<UserDetailsDto> ToDto(ApplicationUser user) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        EmailConfirmed = user.EmailConfirmed,
        LockoutEnabled = user.LockoutEnabled,
        LockoutEnd = user.LockoutEnd,
        TwoFactorEnabled = user.TwoFactorEnabled,
        Roles = (await userManager.GetRolesAsync(user)).ToArray(),
    };

    /// <summary>把 IdentityResult 错误转换为 BadRequest 响应。</summary>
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
