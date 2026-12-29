using ClosedXML.Excel;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Infrastructure.Import;

public class PurchaseOrderExcelImportService : IPurchaseOrderExcelImportService
{
    public PurchaseOrderExcelImportResult Parse(Stream fileStream)
    {
        var result = new PurchaseOrderExcelImportResult();

        using var workbook = new XLWorkbook(fileStream);

        var itemsSheet = workbook.Worksheets.FirstOrDefault(w => string.Equals(w.Name, "Items", StringComparison.OrdinalIgnoreCase))
            ?? workbook.Worksheets.FirstOrDefault();

        if (itemsSheet is null)
        {
            result.Errors.Add("The workbook has no sheets.");
            return result;
        }

        ParseItems(itemsSheet, result);

        var partnersSheet = workbook.Worksheets.FirstOrDefault(w => string.Equals(w.Name, "Partners", StringComparison.OrdinalIgnoreCase));
        if (partnersSheet is not null)
        {
            ParsePartners(partnersSheet, result);
        }

        return result;
    }

    private static void ParseItems(IXLWorksheet sheet, PurchaseOrderExcelImportResult result)
    {
        var headers = ReadHeaders(sheet);
        var skuCol = FindColumn(headers, "SKU", "Product SKU", "Product Sku");
        var qtyCol = FindColumn(headers, "Quantity", "Qty");
        var costCol = FindColumn(headers, "Unit Cost", "UnitCost", "Cost");
        var nameCol = FindColumn(headers, "Name", "Product Name");
        var categoryCol = FindColumn(headers, "Category");
        var productTypeCol = FindColumn(headers, "Product Type", "ProductType", "Type");
        var sellingPriceCol = FindColumn(headers, "Selling Price", "SellingPrice");
        var deliveryChargeCol = FindColumn(headers, "Delivery Charge", "DeliveryCharge");
        var otherChargeCol = FindColumn(headers, "Other Charge", "OtherCharge");

        if (qtyCol is null || costCol is null)
        {
            result.Errors.Add($"'{sheet.Name}' sheet must have Quantity and Unit Cost columns.");
            return;
        }

        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var row = 2; row <= lastRow; row++)
        {
            var sku = skuCol is null ? string.Empty : sheet.Cell(row, skuCol.Value).GetString().Trim();
            var qtyText = sheet.Cell(row, qtyCol.Value).GetString().Trim();
            var costText = sheet.Cell(row, costCol.Value).GetString().Trim();
            var name = GetOptional(sheet, row, nameCol);
            var categoryName = GetOptional(sheet, row, categoryCol);
            var productTypeName = GetOptional(sheet, row, productTypeCol);

            if (sku.Length == 0 && qtyText.Length == 0 && costText.Length == 0 && name is null && categoryName is null && productTypeName is null)
            {
                continue;
            }

            if (!int.TryParse(qtyText, out var quantity) || quantity <= 0)
            {
                result.Errors.Add($"Items row {row}: quantity '{qtyText}' is not a valid positive whole number.");
                continue;
            }

            if (!decimal.TryParse(costText, out var unitCost) || unitCost < 0)
            {
                result.Errors.Add($"Items row {row}: unit cost '{costText}' is not a valid number.");
                continue;
            }

            result.Items.Add(new ImportedPurchaseOrderItemRow
            {
                RowNumber = row,
                Sku = sku,
                Quantity = quantity,
                UnitCost = unitCost,
                Name = name,
                CategoryName = categoryName,
                ProductTypeName = productTypeName,
                SellingPrice = GetOptionalDecimal(sheet, row, sellingPriceCol),
                DeliveryCharge = GetOptionalDecimal(sheet, row, deliveryChargeCol),
                OtherCharge = GetOptionalDecimal(sheet, row, otherChargeCol)
            });
        }
    }

    private static void ParsePartners(IXLWorksheet sheet, PurchaseOrderExcelImportResult result)
    {
        var headers = ReadHeaders(sheet);
        var nameCol = FindColumn(headers, "Partner Name", "Partner", "Name");
        var pctCol = FindColumn(headers, "Share Percentage", "Share %", "SharePercentage", "Share");
        var newAmountCol = FindColumn(headers, "New Amount", "NewAmount");
        var reinvestAmountCol = FindColumn(headers, "Reinvest Amount", "ReinvestAmount", "Reinvested Amount", "Reinvestment");

        if (nameCol is null || pctCol is null)
        {
            result.Errors.Add($"'{sheet.Name}' sheet must have Partner Name and Share Percentage columns.");
            return;
        }

        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var row = 2; row <= lastRow; row++)
        {
            var name = sheet.Cell(row, nameCol.Value).GetString().Trim();
            if (name.Length == 0)
            {
                continue;
            }

            var pctText = sheet.Cell(row, pctCol.Value).GetString().Trim();
            if (!decimal.TryParse(pctText, out var sharePercentage) || sharePercentage <= 0)
            {
                result.Errors.Add($"Partners row {row}: share percentage '{pctText}' is not valid.");
                continue;
            }

            result.Partners.Add(new ImportedPurchaseOrderPartnerRow
            {
                RowNumber = row,
                PartnerName = name,
                SharePercentage = sharePercentage,
                NewAmount = GetOptionalDecimal(sheet, row, newAmountCol),
                ReinvestAmount = GetOptionalDecimal(sheet, row, reinvestAmountCol)
            });
        }
    }

    private static Dictionary<string, int> ReadHeaders(IXLWorksheet sheet)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lastCol = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        var headerRow = sheet.Row(1);

        for (var col = 1; col <= lastCol; col++)
        {
            var text = headerRow.Cell(col).GetString().Trim();
            if (text.Length > 0)
            {
                map[text] = col;
            }
        }

        return map;
    }

    private static string? GetOptional(IXLWorksheet sheet, int row, int? column)
    {
        if (column is null)
        {
            return null;
        }

        var text = sheet.Cell(row, column.Value).GetString().Trim();
        return text.Length == 0 ? null : text;
    }

    private static decimal? GetOptionalDecimal(IXLWorksheet sheet, int row, int? column)
    {
        var text = GetOptional(sheet, row, column);
        return text is not null && decimal.TryParse(text, out var value) ? value : null;
    }

    private static int? FindColumn(Dictionary<string, int> headers, params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            if (headers.TryGetValue(alias, out var col))
            {
                return col;
            }
        }

        return null;
    }

    public byte[] GenerateTemplate()
    {
        using var workbook = new XLWorkbook();

        var items = workbook.Worksheets.Add("Items");
        items.Cell(1, 1).Value = "SKU";
        items.Cell(1, 2).Value = "Quantity";
        items.Cell(1, 3).Value = "Unit Cost";
        items.Cell(1, 4).Value = "Name";
        items.Cell(1, 5).Value = "Category";
        items.Cell(1, 6).Value = "Product Type";
        items.Cell(1, 7).Value = "Selling Price";
        items.Cell(1, 8).Value = "Delivery Charge";
        items.Cell(1, 9).Value = "Other Charge";
        items.Row(1).Style.Font.Bold = true;

        // Existing SKU: only SKU/Quantity/Unit Cost matter; Name/Category/Product Type are ignored.
        items.Cell(2, 1).Value = "001";
        items.Cell(2, 2).Value = 10;
        items.Cell(2, 3).Value = 150.00;
        items.Cell(2, 7).Value = 250.00;
        items.Cell(2, 8).Value = 10.00;
        items.Cell(2, 9).Value = 0;

        // Blank SKU: Name, Category, and Product Type create a new product with an auto-generated SKU.
        items.Cell(3, 2).Value = 5;
        items.Cell(3, 3).Value = 200.00;
        items.Cell(3, 4).Value = "Example New Product";
        items.Cell(3, 5).Value = "Some Category";
        items.Cell(3, 6).Value = "Some Product Type";
        items.Cell(3, 7).Value = 300.00;
        items.Cell(3, 8).Value = 15.00;
        items.Cell(3, 9).Value = 0;

        items.Cell(5, 11).Value = "Note: enter an existing SKU to reuse that product. Leave SKU blank and provide Name, Category, and Product Type to create a new product with an automatic SKU. Selling Price/Delivery Charge/Other Charge are optional and pre-fill the Receive page for verification.";
        items.Cell(5, 11).Style.Font.Italic = true;
        items.Cell(5, 11).Style.Font.FontColor = XLColor.Gray;

        items.Columns(1, 9).AdjustToContents();

        var partners = workbook.Worksheets.Add("Partners");
        partners.Cell(1, 1).Value = "Partner Name";
        partners.Cell(1, 2).Value = "Share Percentage";
        partners.Cell(1, 3).Value = "New Amount";
        partners.Cell(1, 4).Value = "Reinvest Amount";
        partners.Row(1).Style.Font.Bold = true;

        // Shares must add up to 100% — with the Items sheet above totaling ₹2,500, that's
        // 50/25/25% below, i.e. ₹1,250 / ₹625 / ₹625. Each row shows a different way to split
        // its share between fresh cash and reinvestment.

        // Partner A: both New Amount and Reinvest Amount left blank - the whole ₹1,250 share is
        // treated as fresh cash, same as if the columns didn't exist at all.
        partners.Cell(2, 1).Value = "Partner A";
        partners.Cell(2, 2).Value = 50;

        // Partner B: New Amount filled in directly. ₹250 is fresh cash, and the REMAINING ₹375 of
        // their ₹625 share is automatically recorded as reinvested - Reinvest Amount is left
        // blank for this row.
        partners.Cell(3, 1).Value = "Partner B";
        partners.Cell(3, 2).Value = 25;
        partners.Cell(3, 3).Value = 250.00;

        // Partner C: the reverse - Reinvest Amount filled in directly instead. ₹375 is explicitly
        // reinvested from profit/sale cost they've already recovered, and New Amount (₹250) is
        // worked out automatically - this is usually the easier column to fill in, since you
        // typically know how much a partner is reinvesting before you know their exact share.
        partners.Cell(4, 1).Value = "Partner C";
        partners.Cell(4, 2).Value = 25;
        partners.Cell(4, 4).Value = 375.00;

        // Column 1 (Partner Name) is left blank here on purpose so this note row is skipped on re-import.
        partners.Cell(6, 6).Value = "Note: fill in EITHER New Amount OR Reinvest Amount per partner, not both — New Amount wins if both are given. Reinvesting means funding some or all of a partner's share from profit/sale cost they've already recovered instead of new money changing hands. Leave both blank (Partner A) to fund the whole share with fresh cash.";
        partners.Cell(6, 6).Style.Font.Italic = true;
        partners.Cell(6, 6).Style.Font.FontColor = XLColor.Gray;

        partners.Columns(1, 4).AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
