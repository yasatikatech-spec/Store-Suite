namespace StoreSuiteSM.Domain.Entities;

// A customer's "notify me" ask on an out-of-stock product. There's no email/SMS integration in
// this app - contact is a WhatsApp number, same channel used everywhere else in the store, and
// notifying is a manual admin action (see StockNotificationRequestService.MarkProductNotifiedAsync).
public class StockNotificationRequest : BaseEntity
{
    public int ProductItemId { get; set; }
    public ProductItem ProductItem { get; set; } = null!;

    public string ContactValue { get; set; } = string.Empty;
    public bool IsNotified { get; set; }
}
