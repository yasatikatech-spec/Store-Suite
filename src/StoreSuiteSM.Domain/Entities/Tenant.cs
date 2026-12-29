namespace StoreSuiteSM.Domain.Entities;

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? CustomDomain { get; set; }
    public string ConnectionString { get; set; } = string.Empty;
    public string PlanName { get; set; } = "Starter";
    public bool IsActive { get; set; } = true;
}

public class SuperAdminAccount : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Platform SuperAdmin";
    public bool IsActive { get; set; } = true;
}
