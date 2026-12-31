using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Services;

public interface IBusinessTypeSeederService
{
    Task<BusinessTypeSeedResult> SeedAsync(
        ApplicationDbContext dbContext,
        string businessTypeCode,
        CancellationToken cancellationToken = default);
}

public sealed record BusinessTypeSeedResult(
    int ProductTypesAdded,
    int AttributesAdded,
    int CategoriesAdded);

public sealed class BusinessTypeSeederService : IBusinessTypeSeederService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<BusinessTypeSeedResult> SeedAsync(
        ApplicationDbContext dbContext,
        string businessTypeCode,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = businessTypeCode.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedCode) || normalizedCode == "other")
        {
            return new BusinessTypeSeedResult(0, 0, 0);
        }

        var template = await LoadTemplateAsync(normalizedCode, cancellationToken);
        if (template is null || (template.ProductTypes.Count == 0 && template.Categories.Count == 0))
        {
            return new BusinessTypeSeedResult(0, 0, 0);
        }

        var ownsTransaction = dbContext.Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        try
        {
            var existingTypes = await dbContext.ProductTypes
                .Include(t => t.Attributes)
                .ToListAsync(cancellationToken);

            var existingCategories = await dbContext.Categories.ToListAsync(cancellationToken);
            var (addedTypes, addedAttributes, addedCategories) = ApplyTemplate(
                template,
                existingTypes,
                existingCategories,
                pt => dbContext.ProductTypes.Add(pt),
                cat => dbContext.Categories.Add(cat));

            await dbContext.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return new BusinessTypeSeedResult(addedTypes.Count, addedAttributes, addedCategories.Count);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw;
        }
    }

    public static (List<ProductType> AddedTypes, int AttributesAdded, List<Category> AddedCategories) ApplyTemplate(
        BusinessTypeTemplate template,
        IList<ProductType> existingTypes,
        IList<Category> existingCategories,
        Action<ProductType>? onAddType = null,
        Action<Category>? onAddCategory = null)
    {
        var typeByName = existingTypes.ToDictionary(t => t.Name.Trim(), StringComparer.OrdinalIgnoreCase);
        var addedTypes = new List<ProductType>();
        var attributesAdded = 0;

        foreach (var ptDef in template.ProductTypes)
        {
            var ptName = ptDef.Name.Trim();
            if (!typeByName.TryGetValue(ptName, out var productType))
            {
                productType = new ProductType
                {
                    Name = ptName,
                    Unit = string.IsNullOrWhiteSpace(ptDef.Unit) ? "Piece" : ptDef.Unit.Trim(),
                    TracksStock = ptDef.TracksStock,
                    AllowsDecimalQuantity = ptDef.AllowsDecimalQuantity,
                    IsActive = true
                };
                onAddType?.Invoke(productType);
                existingTypes.Add(productType);
                typeByName[ptName] = productType;
                addedTypes.Add(productType);
            }

            var existingAttrNames = productType.Attributes
                .Select(a => a.Name.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var nextOrder = productType.Attributes.Count > 0
                ? productType.Attributes.Max(a => a.DisplayOrder) + 1
                : 0;

            foreach (var attrDef in ptDef.Attributes)
            {
                var attrName = attrDef.Name.Trim();
                if (existingAttrNames.Contains(attrName)) continue;

                var dataType = Enum.TryParse<ProductAttributeDataType>(attrDef.DataType, ignoreCase: true, out var parsed)
                    ? parsed
                    : ProductAttributeDataType.Text;

                productType.Attributes.Add(new ProductTypeAttribute
                {
                    Name = attrName,
                    DataType = dataType,
                    IsRequired = attrDef.IsRequired,
                    IsVariant = attrDef.IsVariant,
                    DisplayOrder = nextOrder++,
                    DefaultValue = string.IsNullOrWhiteSpace(attrDef.DefaultValue) ? null : attrDef.DefaultValue.Trim()
                });
                existingAttrNames.Add(attrName);
                attributesAdded++;
            }
        }

        var addedCategories = new List<Category>();
        foreach (var catDef in template.Categories)
        {
            var catName = catDef.Name.Trim();
            var defaultPtName = catDef.DefaultProductType
                ?? catDef.Subcategories.FirstOrDefault()?.ProductTypes.FirstOrDefault();

            if (string.IsNullOrWhiteSpace(defaultPtName) || !typeByName.TryGetValue(defaultPtName.Trim(), out var parentProductType))
            {
                parentProductType = typeByName.Values.FirstOrDefault();
            }

            if (parentProductType is null) continue;

            var parentCategory = existingCategories.FirstOrDefault(
                c => c.ParentCategory is null && c.ParentCategoryId is null && c.Name.Trim().Equals(catName, StringComparison.OrdinalIgnoreCase));

            if (parentCategory is null)
            {
                parentCategory = new Category
                {
                    Name = catName,
                    ProductTypeId = parentProductType.Id,
                    ProductType = parentProductType,
                    IsActive = true
                };
                onAddCategory?.Invoke(parentCategory);
                existingCategories.Add(parentCategory);
                addedCategories.Add(parentCategory);
            }

            foreach (var subDef in catDef.Subcategories)
            {
                var subName = subDef.Name.Trim();
                var subPtName = subDef.ProductTypes.FirstOrDefault();
                var subProductType = (!string.IsNullOrWhiteSpace(subPtName) && typeByName.TryGetValue(subPtName.Trim(), out var resolved))
                    ? resolved
                    : parentProductType;

                var existingSub = existingCategories.FirstOrDefault(
                    c => (c.ParentCategory == parentCategory || (parentCategory.Id != 0 && c.ParentCategoryId == parentCategory.Id))
                         && c.Name.Trim().Equals(subName, StringComparison.OrdinalIgnoreCase));

                if (existingSub is null)
                {
                    var subCategory = new Category
                    {
                        Name = subName,
                        ParentCategory = parentCategory,
                        ParentCategoryId = parentCategory.Id != 0 ? parentCategory.Id : null,
                        ProductTypeId = subProductType.Id,
                        ProductType = subProductType,
                        IsActive = true
                    };
                    onAddCategory?.Invoke(subCategory);
                    existingCategories.Add(subCategory);
                    addedCategories.Add(subCategory);
                }
            }
        }

        return (addedTypes, attributesAdded, addedCategories);
    }

    public static async Task<BusinessTypeTemplate?> LoadTemplateAsync(string code, CancellationToken cancellationToken = default)
    {
        var fileName = $"{code}.json";
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Templates", "BusinessTypes", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "Templates", "BusinessTypes", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "src", "StoreSuiteSM.Infrastructure", "Templates", "BusinessTypes", fileName)
        };

        var path = candidates.FirstOrDefault(File.Exists);
        if (path is null)
        {
            return null;
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<BusinessTypeTemplate>(stream, JsonOptions, cancellationToken);
    }

    public sealed class BusinessTypeTemplate
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<ProductTypeTemplate> ProductTypes { get; set; } = new();
        public List<CategoryTemplate> Categories { get; set; } = new();
    }

    public sealed class ProductTypeTemplate
    {
        public string Name { get; set; } = string.Empty;
        public string Unit { get; set; } = "Piece";
        public bool TracksStock { get; set; } = true;
        public bool AllowsDecimalQuantity { get; set; }
        public List<AttributeTemplate> Attributes { get; set; } = new();
    }

    public sealed class AttributeTemplate
    {
        public string Name { get; set; } = string.Empty;
        public string DataType { get; set; } = "Text";
        public bool IsRequired { get; set; }
        public bool IsVariant { get; set; }
        public string? DefaultValue { get; set; }
    }

    public sealed class CategoryTemplate
    {
        public string Name { get; set; } = string.Empty;
        public string? DefaultProductType { get; set; }
        public List<SubcategoryTemplate> Subcategories { get; set; } = new();
    }

    public sealed class SubcategoryTemplate
    {
        public string Name { get; set; } = string.Empty;
        public List<string> ProductTypes { get; set; } = new();
    }
}
