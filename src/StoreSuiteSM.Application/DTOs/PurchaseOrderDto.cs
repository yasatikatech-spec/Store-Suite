using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs;

public class PurchaseOrderDto
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string? PurchaseInvoiceNumber { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public PurchaseOrderStatus Status { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
    public decimal GrandTotal { get; set; }

    public SupplierPaymentStatus PaymentStatus { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public decimal? BalanceAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }

    public List<PurchaseOrderItemDto> Items { get; set; } = new();
    public List<PurchaseOrderPartnerDto> PartnerShares { get; set; } = new();
    public List<PurchaseReturnDto> Returns { get; set; } = new();
}

public class PurchaseOrderPartnerDto
{
    public int PartnerId { get; set; }
    public string PartnerName { get; set; } = string.Empty;
    public decimal SharePercentage { get; set; }

    /// <summary>Fresh-cash portion of this share; the rest is reinvested profit. See
    /// PurchaseOrderPartner.NewAmount for why this distinction matters.</summary>
    public decimal NewAmount { get; set; }

    /// <summary>How NewAmount was paid in - only meaningful when NewAmount > 0.</summary>
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    /// <summary>Read-only, filled in by ToDto: order.TotalAmount * SharePercentage / 100.</summary>
    public decimal ShareAmount { get; set; }

    /// <summary>Read-only, filled in by ToDto: ShareAmount - NewAmount.</summary>
    public decimal ReinvestedAmount { get; set; }
}

public class PurchaseOrderItemDto
{
    public decimal QuantityReturned { get; set; }
    public decimal QuantityReturnable { get; set; }
    public int Id { get; set; }
    public int ProductItemId { get; set; }
    public string ProductItemSku { get; set; } = string.Empty;
    public string ProductItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal GstRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }

    /// <summary>Carried from Create/Excel-import time so Receive can pre-fill instead of the
    /// admin re-typing them. Null when not supplied at creation.</summary>
    public decimal? SellingPrice { get; set; }
    public decimal? DeliveryCharge { get; set; }
    public decimal? OtherCharge { get; set; }

    public string ProductTypeName { get; set; } = string.Empty;
    public List<ProductAttributeValueDto> AttributeValues { get; set; } = new();
}

public class ReceivePurchaseOrderLineItemDto
{
    public int PurchaseOrderItemId { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal OtherCharge { get; set; }
    public List<string>? SerialNumbers { get; set; }
}
