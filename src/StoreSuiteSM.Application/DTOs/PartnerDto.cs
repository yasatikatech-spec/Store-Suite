namespace StoreSuiteSM.Application.DTOs;

public class PartnerDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ContactNumber { get; set; }
    public bool IsActive { get; set; }
    public decimal DefaultPurchaseSharePercentage { get; set; }
    public string? UserId { get; set; }
    public string? UserEmail { get; set; }
}

public class CreatePartnerDto
{
    public string Name { get; set; } = string.Empty;
    public string? ContactNumber { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Set to link the partner to an existing user account.</summary>
    public string? ExistingUserId { get; set; }

    /// <summary>Set (when ExistingUserId is not) to provision a brand-new login for this partner.</summary>
    public string? NewUserEmail { get; set; }
}

public class UpdatePartnerDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ContactNumber { get; set; }
    public bool IsActive { get; set; }
}

public class PartnerUserOptionDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class DefaultPartnerShareDto
{
    public int PartnerId { get; set; }
    public decimal SharePercentage { get; set; }
}

public class PartnerCreationResultDto
{
    public PartnerDto Partner { get; set; } = null!;

    /// <summary>Only set when CreateAsync provisioned a brand-new login for this partner.</summary>
    public string? GeneratedPassword { get; set; }
}
