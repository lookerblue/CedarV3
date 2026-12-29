using System.ComponentModel.DataAnnotations;

namespace CedarWeb.Client.Models;

public sealed class RoleAdminListItemDto
{
    [Display(Name = "角色ID")]
    public string Id { get; set; } = "";

    [Display(Name = "角色名")]
    public string Name { get; set; } = "";

    [Display(Name = "用户数量")]
    public int UserCount { get; set; }
}

public sealed class RoleDetailsDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int UserCount { get; set; }
}

public sealed class RoleUsersDto
{
    public IReadOnlyList<string> UserIds { get; set; } = Array.Empty<string>();
    public IReadOnlyList<RoleUserDto> Users { get; set; } = Array.Empty<RoleUserDto>();
}

public sealed class RoleUserDto
{
    public string Id { get; set; } = "";
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
}

public sealed class UpdateRoleUsersRequest
{
    public IReadOnlyList<string> UserIds { get; set; } = Array.Empty<string>();
}

public sealed class CreateRoleRequest
{
    [Required(ErrorMessage = "请输入角色名")]
    [StringLength(256)]
    public string Name { get; set; } = "";
}

public sealed class UpdateRoleRequest
{
    [Required(ErrorMessage = "请输入角色名")]
    [StringLength(256)]
    public string Name { get; set; } = "";
}
