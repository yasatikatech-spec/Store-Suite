namespace StoreSuiteSM.Application.Interfaces;

public class ImportedPurchaseOrderItemRow
{
    public int RowNumber { get; set; }
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }

    /// <summary>Required when SKU is blank so the importer can create a new product. Ignored when
    /// SKU identifies an existing catalog product.</summary>
    public string? Name { get; set; }
    public string? CategoryName { get; set; }
    public string? ProductTypeName { get; set; }

    /// <summary>Optional — when given, these pre-fill the Receive page for this line so the admin
    /// only has to verify/adjust instead of re-typing every value from scratch.</summary>
    public decimal? SellingPrice { get; set; }
    public decimal? DeliveryCharge { get; set; }
    public decimal? OtherCharge { get; set; }
}

public class ImportedPurchaseOrderPartnerRow
{
    public int RowNumber { get; set; }
    public string PartnerName { get; set; } = string.Empty;
    public decimal SharePercentage { get; set; }

    /// <summary>Fresh-cash portion of this partner's share. If both this and ReinvestAmount are
    /// blank, the whole share is treated as fresh cash. If only this is given, it's used as-is.</summary>
    public decimal? NewAmount { get; set; }

    /// <summary>Explicit alternative to NewAmount: how much of this partner's share is instead
    /// funded from profit/sale cost they've already recovered. Only used when NewAmount is
    /// blank — NewAmount wins if both are given, since it's the more direct value. The caller
    /// resolves this against the share amount once the order total is known.</summary>
    public decimal? ReinvestAmount { get; set; }
}

public class PurchaseOrderExcelImportResult
{
    public List<ImportedPurchaseOrderItemRow> Items { get; set; } = new();
    public List<ImportedPurchaseOrderPartnerRow> Partners { get; set; } = new();

    /// <summary>Row-level or sheet-level problems found while parsing (e.g. missing columns,
    /// unreadable numbers) — these are about the file's shape, not whether a SKU/partner name
    /// actually exists, which the caller checks afterward against real data.</summary>
    public List<string> Errors { get; set; } = new();
}

/// <summary>Parses a purchase order bulk-entry workbook: an "Items" sheet (optional SKU,
/// Quantity, Unit Cost) and an optional "Partners" sheet (Partner Name, Share Percentage, New
/// Amount). Only reads the file's shape — resolving SKU/partner name to real Ids is the caller's
/// job, since that needs the product/partner repositories this layer doesn't depend on.</summary>
public interface IPurchaseOrderExcelImportService
{
    PurchaseOrderExcelImportResult Parse(Stream fileStream);

    /// <summary>A starter workbook with the expected sheets/columns and one example row each.</summary>
    byte[] GenerateTemplate();
}
