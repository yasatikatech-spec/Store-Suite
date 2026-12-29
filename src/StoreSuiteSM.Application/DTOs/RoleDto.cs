namespace StoreSuiteSM.Application.DTOs;

public class RoleDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsBuiltIn { get; set; }
    public int UserCount { get; set; }
    public List<RolePermissionItemDto> Permissions { get; set; } = new();
}

public class RolePermissionItemDto
{
    public string ModuleKey { get; set; } = string.Empty;
    public string ModuleDisplayName { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
}

public class UserWithRoleDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? RoleName { get; set; }
}
