namespace StoreSuiteSM.Application.DTOs;

public class StockNotificationRequestDto
{
    public int Id { get; set; }
    public int ProductItemId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ContactValue { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
