namespace StoreSuiteSM.Application.DTOs;

public class CreatePurchaseReturnDto
{
    public int PurchaseOrderId { get; set; }
    public Guid RequestId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public List<CreatePurchaseReturnItemDto> Items { get; set; } = new();
}

public class CreatePurchaseReturnItemDto
{
    public int PurchaseOrderItemId { get; set; }
    public decimal Quantity { get; set; }
}

public class PurchaseReturnDto
{
    public int Id { get; set; }
    public DateTime ReturnDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public List<PurchaseReturnItemDto> Items { get; set; } = new();
    public decimal TotalAmount => Items.Sum(i => i.Quantity * i.UnitCost);
}

public class PurchaseReturnItemDto
{
    public int PurchaseOrderItemId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
}
