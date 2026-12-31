namespace StoreSuiteSM.Domain.Entities;

public class BusinessType : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class SubscriptionPlan : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal MonthlyPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }

    /// <summary>JSON array of AppModule keys enabled for this plan.</summary>
    public string EnabledModulesJson { get; set; } = "[]";
}

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? CustomDomain { get; set; }
    public string ConnectionString { get; set; } = string.Empty;
    public int? BusinessTypeId { get; set; }
    public BusinessType? BusinessType { get; set; }
    public int? SubscriptionPlanId { get; set; }
    public SubscriptionPlan? SubscriptionPlan { get; set; }
    public string PlanName { get; set; } = "Basic";
    public string SubscriptionStatus { get; set; } = "Active";
    public DateTime? SubscriptionExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SuperAdminAccount : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Platform SuperAdmin";
    public bool IsActive { get; set; } = true;
}
