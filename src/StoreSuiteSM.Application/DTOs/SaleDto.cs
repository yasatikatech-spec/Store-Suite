using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs;

public class SaleDto
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal RoundOffAmount { get; set; }
    public decimal GrandTotal { get; set; }

    public PaymentStatus PaymentStatus { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public decimal? BalanceAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }

    public List<SaleItemDto> Items { get; set; } = new();
    public List<ExpenseDto> Expenses { get; set; } = new();
}

public class SaleItemDto
{
    public int Id { get; set; }
    public int ProductBatchId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public string ProductItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal UnitCost { get; set; }
    public decimal Discount { get; set; }
    public decimal GstRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }

    /// <summary>Sum of every SaleReturnItem.Quantity recorded against this line - Quantity itself
    /// is never mutated when items are returned (see SaleReturn), so this is how much of it has
    /// already come back. MaxReturnable on a new return = Quantity - ReturnedQuantity.</summary>
    public decimal ReturnedQuantity { get; set; }

    public string ProductTypeName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public List<ProductAttributeValueDto> AttributeValues { get; set; } = new();
    public List<string>? SerialNumbers { get; set; }
}

public class SaleReturnDto
{
    public int Id { get; set; }
    public int SaleId { get; set; }
    public DateTime ReturnDate { get; set; }
    public string? Reason { get; set; }
    public SaleReturnType Type { get; set; }
    public decimal RefundAmount { get; set; }
    public PaymentMethod RefundMethod { get; set; }
    public decimal NewItemsTotal { get; set; }

    /// <summary>Positive = customer still owes more for the exchange's new items; negative =
    /// they're still owed a refund; 0 for a plain Return (NewItemsTotal is always 0 there).</summary>
    public decimal SettlementAmount => NewItemsTotal - RefundAmount;

    public List<SaleReturnItemDto> Items { get; set; } = new();
}

public class SaleReturnItemDto
{
    public int SaleItemId { get; set; }
    public string ProductItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

/// <summary>One line the admin is returning: which original SaleItem, how much of it.</summary>
public class ReturnLineDto
{
    public int SaleItemId { get; set; }
    public decimal Quantity { get; set; }
}

public class CreateSaleReturnDto
{
    public int SaleId { get; set; }
    public string? Reason { get; set; }
    public decimal RefundAmount { get; set; }
    public PaymentMethod RefundMethod { get; set; } = PaymentMethod.Cash;
    public List<ReturnLineDto> Lines { get; set; } = new();
}

/// <summary>One new item being added as part of an Exchange - same shape as SaleItemDto's
/// create-time fields.</summary>
public class NewSaleItemLineDto
{
    public int ProductBatchId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal UnitCost { get; set; }
    public decimal Discount { get; set; }
}

public class CreateSaleExchangeDto
{
    public int SaleId { get; set; }
    public string? Reason { get; set; }

    /// <summary>Value credited for the returned items - defaults to their original price but can
    /// be lowered (an implicit restocking fee).</summary>
    public decimal RefundAmount { get; set; }
    public PaymentMethod RefundMethod { get; set; } = PaymentMethod.Cash;
    public List<ReturnLineDto> ReturnLines { get; set; } = new();
    public List<NewSaleItemLineDto> NewItems { get; set; } = new();
}

/// <summary>Result of processing a Return or Exchange - SettlementAmount is informational only
/// (positive = collect more from the customer, negative = refund more) and is not wired into
/// Sale.PaymentStatus/BalanceAmount in this version.</summary>
public class SaleReturnResultDto
{
    public int SaleReturnId { get; set; }
    public decimal RefundAmount { get; set; }
    public decimal NewItemsTotal { get; set; }
    public decimal SettlementAmount { get; set; }
}
