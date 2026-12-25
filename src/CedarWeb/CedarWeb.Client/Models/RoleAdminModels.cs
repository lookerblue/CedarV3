using System.ComponentModel.DataAnnotations;

namespace CedarWeb.Client.Models;

public sealed class RoleAdminListItemDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int UserCount { get; set; }
}

public sealed class RoleDetailsDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int UserCount { get; set; }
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
