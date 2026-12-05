using System.ComponentModel.DataAnnotations;

namespace CedarWeb.Client.Models;

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public sealed class UserListItemDto
{
    public string Id { get; set; } = "";
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool LockoutEnabled { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd > DateTimeOffset.UtcNow;
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
}

public sealed class UserDetailsDto
{
    public string Id { get; set; } = "";
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool LockoutEnabled { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd > DateTimeOffset.UtcNow;
}

public sealed class CreateUserRequest
{
    [Required(ErrorMessage = "请输入用户名")]
    [StringLength(256)]
    public string UserName { get; set; } = "";

    [EmailAddress(ErrorMessage = "邮箱格式不正确")]
    [StringLength(256)]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "手机号格式不正确")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "请输入初始密码")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "密码长度需在 6 到 100 位之间")]
    public string Password { get; set; } = "";

    public bool EmailConfirmed { get; set; }
    public bool LockoutEnabled { get; set; } = true;
}

public sealed class UpdateUserRequest
{
    [Required(ErrorMessage = "请输入用户名")]
    [StringLength(256)]
    public string UserName { get; set; } = "";

    [EmailAddress(ErrorMessage = "邮箱格式不正确")]
    [StringLength(256)]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "手机号格式不正确")]
    public string? PhoneNumber { get; set; }

    public bool EmailConfirmed { get; set; }
    public bool LockoutEnabled { get; set; }
}

public sealed class ResetPasswordRequest
{
    [Required(ErrorMessage = "请输入新密码")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "密码长度需在 6 到 100 位之间")]
    public string NewPassword { get; set; } = "";
}

public sealed class ApiErrorResult
{
    public string? Message { get; set; }
    public Dictionary<string, string[]> Errors { get; set; } = new();
}
