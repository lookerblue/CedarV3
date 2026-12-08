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
public sealed class UsersController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager) : ControllerBase
{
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

        var items = new List<UserListItemDto>(users.Count);
        foreach (var u in users)
        {
            var roles = await userManager.GetRolesAsync(u);
            items.Add(new UserListItemDto
            {
                Id = u.Id,
                UserName = u.UserName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
                EmailConfirmed = u.EmailConfirmed,
                LockoutEnabled = u.LockoutEnabled,
                LockoutEnd = u.LockoutEnd,
                Roles = roles.ToArray(),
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

    [HttpGet("{id}")]
    public async Task<ActionResult<UserDetailsDto>> GetUser(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        return user is null ? NotFound() : Ok(await ToDto(user));
    }

    [HttpPost]
    public async Task<ActionResult<UserDetailsDto>> Create(CreateUserRequest request)
    {
        var user = new ApplicationUser
        {
            UserName = request.UserName,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            EmailConfirmed = request.EmailConfirmed,
            LockoutEnabled = request.LockoutEnabled,
        };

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
            return IdentityError(result);
        }

        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, await ToDto(user));
    }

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

    private static readonly JsonSerializerOptions FilterJsonOptions = new(JsonSerializerDefaults.Web);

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
