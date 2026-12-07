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
public sealed class UsersController(UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<UserListItemDto>>> GetUsers(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDesc = false)
    {
        //Thread.Sleep(5000); // 模拟延迟，方便前端测试 loading 效果

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 1000);

        var query = userManager.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                (u.UserName != null && u.UserName.Contains(term)) ||
                (u.Email != null && u.Email.Contains(term)) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(term)));
        }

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
