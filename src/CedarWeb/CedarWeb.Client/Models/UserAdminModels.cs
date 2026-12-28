using System.ComponentModel.DataAnnotations;

namespace CedarWeb.Client.Models;

public sealed class UserListItemDto
{
    [Display(Name = "用户ID")]
    public string Id { get; set; } = "";

    [Display(Name = "用户名")]
    public string? UserName { get; set; }

    [Display(Name = "邮箱")]
    public string? Email { get; set; }

    [Display(Name = "手机号")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "邮箱已确认")]
    public bool EmailConfirmed { get; set; }

    [Display(Name = "启用锁定")]
    public bool LockoutEnabled { get; set; }

    [Display(Name = "锁定结束时间")]
    public DateTimeOffset? LockoutEnd { get; set; }

    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd > DateTimeOffset.UtcNow;

    [Display(Name = "角色")]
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
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd > DateTimeOffset.UtcNow;
}

public sealed class RoleItemDto
{
    public string Id { get; set; } = "";

    [Display(Name = "角色名")]
    public string Name { get; set; } = "";
}

public sealed class UpdateUserRolesRequest
{
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
}

public sealed class CreateUserRequest
{
    [Required(ErrorMessage = "请输入用户名")]
    [StringLength(256)]
    public string UserName { get; set; } = "";

    private string? _email;

    [Required(ErrorMessage = "请输入邮箱")]
    [EmailAddress(ErrorMessage = "邮箱格式不正确")]
    [StringLength(256)]
    public string? Email
    {
        get => _email;
        set => _email = string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private string? _phoneNumber;

    [Phone(ErrorMessage = "手机号格式不正确")]
    public string? PhoneNumber
    {
        get => _phoneNumber;
        set => _phoneNumber = string.IsNullOrWhiteSpace(value) ? null : value;
    }

    [Required(ErrorMessage = "请输入初始密码")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "密码长度需在 6 到 100 位之间")]
    [Display(Name = "初始密码")]
    public string Password { get; set; } = "";

    public bool EmailConfirmed { get; set; }
    public bool LockoutEnabled { get; set; } = true;
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
}

public sealed class UpdateUserRequest
{
    [Required(ErrorMessage = "请输入用户名")]
    [StringLength(256)]
    public string UserName { get; set; } = "";

    private string? _email;

    [Required(ErrorMessage = "请输入邮箱")]
    [EmailAddress(ErrorMessage = "邮箱格式不正确")]
    [StringLength(256)]
    public string? Email
    {
        get => _email;
        set => _email = string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private string? _phoneNumber;

    [Phone(ErrorMessage = "手机号格式不正确")]
    public string? PhoneNumber
    {
        get => _phoneNumber;
        set => _phoneNumber = string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public bool EmailConfirmed { get; set; }
    public bool LockoutEnabled { get; set; }
}

public sealed class ResetPasswordRequest
{
    [Required(ErrorMessage = "请输入新密码")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "密码长度需在 6 到 100 位之间")]
    [Display(Name = "新密码")]
    public string NewPassword { get; set; } = "";
}

public sealed class ApiErrorResult
{
    public string? Message { get; set; }
    public Dictionary<string, string[]> Errors { get; set; } = new();
}
