namespace StoreSuiteSM.Domain.Entities;

public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public interface ICompanyScoped
{
    int CompanyId { get; set; }
}
