using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Services;

public interface IVariantMigrationService
{
    VariantGroupingPreview PreviewGrouping(IReadOnlyList<ProductItem> items);

    Task<VariantMigrationResult> MigrateAsync(
        ApplicationDbContext dbContext,
        int companyId,
        IReadOnlyDictionary<int, string>? approvedGroupOverrides = null,
        CancellationToken cancellationToken = default);
}

public sealed record VariantGroupingItem(
    int ProductItemId,
    string Name,
    string Sku,
    int CategoryId,
    int ProductTypeId,
    string ProposedVariantName);

public sealed record VariantGroupingGroup(
    string ProposedProductName,
    int CategoryId,
    int ProductTypeId,
    IReadOnlyList<VariantGroupingItem> Items);

public sealed record VariantGroupingReviewItem(
    int ProductItemId,
    string Name,
    string Sku,
    string Reason);

public sealed record VariantGroupingPreview(
    IReadOnlyList<VariantGroupingGroup> AutoGroups,
    IReadOnlyList<VariantGroupingReviewItem> NeedsReview,
    IReadOnlyList<VariantGroupingItem> Standalone);

public sealed record VariantMigrationResult(
    int ProductsCreated,
    int VariantsCreated,
    int AttributesCreated,
    int SaleItemsBackfilled);

public sealed class VariantMigrationService : IVariantMigrationService
{
    public VariantGroupingPreview PreviewGrouping(IReadOnlyList<ProductItem> items)
    {
        var candidates = new List<(ProductItem Item, string BaseName, string VariantPart, bool Ambiguous)>();
        var standalone = new List<VariantGroupingItem>();

        foreach (var item in items.OrderBy(i => i.Id))
        {
            var sepIdx = item.Name.LastIndexOf(" - ", StringComparison.Ordinal);
            if (sepIdx <= 0 || sepIdx + 3 >= item.Name.Length)
            {
                standalone.Add(new VariantGroupingItem(item.Id, item.Name, item.Sku, item.CategoryId, item.ProductTypeId, "Default"));
                continue;
            }

            var baseName = item.Name[..sepIdx].Trim();
            var variantPart = item.Name[(sepIdx + 3)..].Trim();
            var ambiguous = baseName.Contains(" - ", StringComparison.Ordinal);
            candidates.Add((item, baseName, variantPart, ambiguous));
        }

        var existingExactNames = items
            .Select(i => i.Name.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var grouped = candidates
            .Where(c => !c.Ambiguous)
            .GroupBy(c => (Base: c.BaseName.ToLowerInvariant(), c.Item.CategoryId, c.Item.ProductTypeId))
            .ToList();

        var autoGroups = new List<VariantGroupingGroup>();
        var needsReview = new List<VariantGroupingReviewItem>();

        foreach (var c in candidates.Where(x => x.Ambiguous))
        {
            needsReview.Add(new VariantGroupingReviewItem(
                c.Item.Id, c.Item.Name, c.Item.Sku,
                "Multiple ' - ' delimiters in name; verify parent product manually."));
        }

        foreach (var g in grouped)
        {
            var list = g.ToList();
            var baseTitle = list[0].BaseName;
            if (list.Count < 2)
            {
                needsReview.Add(new VariantGroupingReviewItem(
                    list[0].Item.Id, list[0].Item.Name, list[0].Item.Sku,
                    "Only one item matches this base name; kept separate until reviewed."));
                continue;
            }

            if (existingExactNames.Contains(baseTitle))
            {
                foreach (var entry in list)
                {
                    needsReview.Add(new VariantGroupingReviewItem(
                        entry.Item.Id, entry.Item.Name, entry.Item.Sku,
                        $"A standalone item named '{baseTitle}' already exists."));
                }
                continue;
            }

            autoGroups.Add(new VariantGroupingGroup(
                baseTitle,
                g.Key.CategoryId,
                g.Key.ProductTypeId,
                list.Select(x => new VariantGroupingItem(
                    x.Item.Id, x.Item.Name, x.Item.Sku, x.Item.CategoryId, x.Item.ProductTypeId, x.VariantPart)).ToList()));
        }

        return new VariantGroupingPreview(autoGroups, needsReview, standalone);
    }

    public async Task<VariantMigrationResult> MigrateAsync(
        ApplicationDbContext dbContext,
        int companyId,
        IReadOnlyDictionary<int, string>? approvedGroupOverrides = null,
        CancellationToken cancellationToken = default)
    {
        var items = await dbContext.ProductItems
            .Include(p => p.AttributeValues)
                .ThenInclude(av => av.ProductTypeAttribute)
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var existingVariantIds = (await dbContext.ProductVariants
            .IgnoreQueryFilters()
            .Where(v => v.CompanyId == companyId)
            .Select(v => v.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        var unmigrated = items.Where(i => !existingVariantIds.Contains(i.Id)).ToList();
        var productsCreated = 0;
        var variantsCreated = 0;
        var attributesCreated = 0;

        if (unmigrated.Count > 0)
        {
            var preview = PreviewGrouping(unmigrated);
            var parentByItemId = new Dictionary<int, (string ParentName, string VariantName, bool IsDefault)>();

            foreach (var g in preview.AutoGroups)
            {
                foreach (var m in g.Items)
                {
                    parentByItemId[m.ProductItemId] = (g.ProposedProductName, m.ProposedVariantName, false);
                }
            }

            foreach (var item in unmigrated)
            {
                if (approvedGroupOverrides is not null && approvedGroupOverrides.TryGetValue(item.Id, out var overrideParent) && !string.IsNullOrWhiteSpace(overrideParent))
                {
                    var sepIdx = item.Name.LastIndexOf(" - ", StringComparison.Ordinal);
                    var variantName = sepIdx > 0 && sepIdx + 3 < item.Name.Length
                        ? item.Name[(sepIdx + 3)..].Trim()
                        : item.Name;
                    parentByItemId[item.Id] = (overrideParent.Trim(), variantName, false);
                }
                else if (!parentByItemId.ContainsKey(item.Id))
                {
                    parentByItemId[item.Id] = (item.Name, "Default", true);
                }
            }

            var existingAttrs = await dbContext.Attributes
                .IgnoreQueryFilters()
                .Where(a => a.CompanyId == companyId)
                .Include(a => a.Values)
                .ToListAsync(cancellationToken);

            var attrByName = existingAttrs.ToDictionary(a => a.Name.Trim(), StringComparer.OrdinalIgnoreCase);

            var createdProducts = new Dictionary<(string Name, int CategoryId, int ProductTypeId), Product>();
            var isNpgsql = dbContext.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

            foreach (var item in unmigrated)
            {
                var (parentName, variantName, isDefault) = parentByItemId[item.Id];
                var productKey = (parentName.ToLowerInvariant(), item.CategoryId, item.ProductTypeId);

                if (!createdProducts.TryGetValue(productKey, out var parentProduct))
                {
                    parentProduct = await dbContext.Products
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(p =>
                            p.CompanyId == companyId &&
                            p.CategoryId == item.CategoryId &&
                            p.ProductTypeId == item.ProductTypeId &&
                            p.Name == parentName, cancellationToken);

                    if (parentProduct is null)
                    {
                        parentProduct = new Product
                        {
                            CompanyId = companyId,
                            Name = parentName,
                            Description = item.Description,
                            CategoryId = item.CategoryId,
                            ProductTypeId = item.ProductTypeId,
                            GstRate = item.GstRate,
                            HsnCode = item.HsnCode,
                            IsActive = item.IsActive,
                            IsPublishedOnline = item.IsPublishedOnline,
                            IsFeatured = item.IsFeatured,
                            CreatedAt = item.CreatedAt,
                            UpdatedAt = item.UpdatedAt
                        };
                        dbContext.Products.Add(parentProduct);
                        await dbContext.SaveChangesAsync(cancellationToken);
                        productsCreated++;
                    }
                    createdProducts[productKey] = parentProduct;
                }

                var variant = new ProductVariant
                {
                    Id = item.Id,
                    CompanyId = companyId,
                    ProductId = parentProduct.Id,
                    Sku = item.Sku,
                    Barcode = item.Barcode,
                    VariantName = variantName,
                    ReorderLevel = item.ReorderLevel,
                    CostPrice = 0m,
                    SellingPrice = item.StorefrontPrice ?? 0m,
                    StorefrontPrice = item.StorefrontPrice,
                    CompareAtPrice = item.CompareAtPrice,
                    IsDefault = isDefault,
                    IsActive = item.IsActive,
                    IsMarkedOutOfStock = item.IsMarkedOutOfStock,
                    CreatedAt = item.CreatedAt,
                    UpdatedAt = item.UpdatedAt
                };

                if (isNpgsql)
                {
                    await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                        INSERT INTO "ProductVariants"
                            ("Id", "CompanyId", "ProductId", "Sku", "Barcode", "VariantName", "ReorderLevel",
                             "CostPrice", "SellingPrice", "StorefrontPrice", "CompareAtPrice",
                             "IsDefault", "IsActive", "IsMarkedOutOfStock", "CreatedAt", "UpdatedAt")
                        OVERRIDING SYSTEM VALUE
                        VALUES
                            ({variant.Id}, {variant.CompanyId}, {variant.ProductId}, {variant.Sku}, {variant.Barcode}, {variant.VariantName}, {variant.ReorderLevel},
                             {variant.CostPrice}, {variant.SellingPrice}, {variant.StorefrontPrice}, {variant.CompareAtPrice},
                             {variant.IsDefault}, {variant.IsActive}, {variant.IsMarkedOutOfStock}, {variant.CreatedAt}, {variant.UpdatedAt})
                        ON CONFLICT ("Id") DO NOTHING
                        """, cancellationToken);
                }
                else
                {
                    dbContext.ProductVariants.Add(variant);
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                variantsCreated++;

                foreach (var oldAttrVal in item.AttributeValues)
                {
                    var attrDef = oldAttrVal.ProductTypeAttribute;
                    if (attrDef is null || string.IsNullOrWhiteSpace(oldAttrVal.Value)) continue;

                    var attrName = attrDef.Name.Trim();
                    if (!attrByName.TryGetValue(attrName, out var catalogAttr))
                    {
                        catalogAttr = new CatalogAttribute
                        {
                            CompanyId = companyId,
                            Name = attrName,
                            DataType = attrDef.DataType,
                            IsActive = true
                        };
                        dbContext.Attributes.Add(catalogAttr);
                        await dbContext.SaveChangesAsync(cancellationToken);
                        attrByName[attrName] = catalogAttr;
                        attributesCreated++;
                    }

                    var trimmedValue = oldAttrVal.Value.Trim();
                    var attrValue = catalogAttr.Values.FirstOrDefault(v =>
                        string.Equals(v.Value, trimmedValue, StringComparison.OrdinalIgnoreCase));

                    if (attrValue is null)
                    {
                        attrValue = new AttributeValue
                        {
                            CompanyId = companyId,
                            AttributeId = catalogAttr.Id,
                            Value = trimmedValue,
                            SortOrder = catalogAttr.Values.Count
                        };
                        catalogAttr.Values.Add(attrValue);
                        dbContext.AttributeValues.Add(attrValue);
                        await dbContext.SaveChangesAsync(cancellationToken);
                    }

                    var alreadyLinked = await dbContext.VariantAttributeValues
                        .IgnoreQueryFilters()
                        .AnyAsync(v =>
                            v.CompanyId == companyId &&
                            v.ProductVariantId == variant.Id &&
                            v.AttributeId == catalogAttr.Id, cancellationToken);

                    if (!alreadyLinked)
                    {
                        dbContext.VariantAttributeValues.Add(new VariantAttributeValue
                        {
                            CompanyId = companyId,
                            ProductVariantId = variant.Id,
                            AttributeId = catalogAttr.Id,
                            AttributeValueId = attrValue.Id,
                            Value = trimmedValue
                        });
                    }
                }

                await dbContext.SaveChangesAsync(cancellationToken);
            }

            if (isNpgsql)
            {
                await dbContext.Database.ExecuteSqlRawAsync("""
                    SELECT setval(
                        pg_get_serial_sequence('"ProductVariants"', 'Id'),
                        COALESCE((SELECT MAX("Id") FROM "ProductVariants"), 1),
                        true);
                    """, cancellationToken);
            }
        }

        var saleItemsToBackfill = await dbContext.SaleItems
            .Include(si => si.ProductBatch)
                .ThenInclude(b => b.ProductItem)
            .Where(si => si.ItemName == string.Empty)
            .ToListAsync(cancellationToken);

        foreach (var si in saleItemsToBackfill)
        {
            si.ItemName = si.ProductBatch?.ProductItem?.Name ?? string.Empty;
        }

        if (saleItemsToBackfill.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return new VariantMigrationResult(productsCreated, variantsCreated, attributesCreated, saleItemsToBackfill.Count);
    }
}
