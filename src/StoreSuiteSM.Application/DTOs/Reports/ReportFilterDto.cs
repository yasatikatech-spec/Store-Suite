namespace StoreSuiteSM.Application.DTOs.Reports;

public class ReportFilterDto
{
    public DateTime FromDate { get; set; } = DateTime.UtcNow.AddMonths(-1);
    public DateTime ToDate { get; set; } = DateTime.UtcNow;
    public int? CategoryId { get; set; }
}
