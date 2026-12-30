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
    public IReadOnlyList<UserClaimDto> Claims { get; set; } = Array.Empty<UserClaimDto>();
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

// 用户声明 / User claim.
public sealed class UserClaimDto
{
    public string Type { get; set; } = "";
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
    public bool IsReadOnly { get; set; }
}

// 预定义的用户声明类型 / Predefined user claim type.
public sealed class UserClaimTypeDto
{
    public string Type { get; set; } = "";
    public string Label { get; set; } = "";
}

// 用户声明请求项 / User claim request item.
public sealed class UserClaimRequest
{
    [Required(ErrorMessage = "请选择声明类型")]
    [Display(Name = "声明类型")]
    public string Type { get; set; } = "";

    [Required(ErrorMessage = "请输入声明值")]
    [StringLength(2048, ErrorMessage = "声明值不能超过 2048 个字符")]
    [Display(Name = "声明值")]
    public string Value { get; set; } = "";
}

// 更新用户声明的完整集合 / Complete set for updating user claims.
public sealed class UpdateUserClaimsRequest
{
    public IReadOnlyList<UserClaimRequest> Claims { get; set; } = Array.Empty<UserClaimRequest>();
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
