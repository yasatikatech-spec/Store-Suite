namespace StoreSuiteSM.Infrastructure.Identity;

public class RolePermission
{
    public int Id { get; set; }
    public string RoleId { get; set; } = string.Empty;
    public string ModuleKey { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
}
