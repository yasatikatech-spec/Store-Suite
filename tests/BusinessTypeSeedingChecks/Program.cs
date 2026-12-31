using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Infrastructure.Services;

var failures = new List<string>();

void Assert(bool condition, string message)
{
    if (!condition) failures.Add(message);
}

// 1. Seed every business type template and verify rules
var expectedCodes = new[] { "textile", "furniture", "cycle-shop", "fancy-shop", "chappal-shop", "other" };
foreach (var code in expectedCodes)
{
    var template = await BusinessTypeSeederService.LoadTemplateAsync(code);
    Assert(template is not null, $"Template '{code}' should load.");
    if (template is null) continue;

    var types = new List<ProductType>();
    var categories = new List<Category>();
    var result = BusinessTypeSeederService.ApplyTemplate(template, types, categories);

    if (code == "other")
    {
        Assert(result.AddedTypes.Count == 0 && result.AddedCategories.Count == 0, "'other' should seed nothing.");
        continue;
    }

    Assert(types.Count > 0, $"'{code}' should seed product types.");
    Assert(categories.Count > 0, $"'{code}' should seed categories and subcategories.");
    Assert(categories.Select(c => c.Name.Trim().ToLowerInvariant()).Distinct().Count() == categories.Count,
        $"'{code}' category and subcategory names must be globally unique (IX_Categories_Name).");
    Assert(categories.Any(c => c.ParentCategory is null) && categories.Any(c => c.ParentCategory is not null),
        $"'{code}' should have both top-level categories and subcategories.");

    // 2. Duplicate seeding idempotency
    var customFirstType = types[0];
    customFirstType.IsActive = false; // simulate tenant edit
    var secondRun = BusinessTypeSeederService.ApplyTemplate(template, types, categories);
    Assert(secondRun.AddedTypes.Count == 0 && secondRun.AttributesAdded == 0 && secondRun.AddedCategories.Count == 0,
        $"'{code}' duplicate seeding must add 0 records.");
    Assert(customFirstType.IsActive == false, $"'{code}' duplicate seeding must preserve existing tenant edits.");
}

// 3. Specific business type rules
var textile = await BusinessTypeSeederService.LoadTemplateAsync("textile");
var tTypes = new List<ProductType>();
var tCats = new List<Category>();
BusinessTypeSeederService.ApplyTemplate(textile!, tTypes, tCats);
var shirting = tTypes.First(t => t.Name == "Shirting");
Assert(shirting.Unit == "Metre" && shirting.AllowsDecimalQuantity && shirting.TracksStock,
    "Textile Shirting must use Metre with decimal quantities and stock tracking.");
var cottonSaree = tTypes.First(t => t.Name == "Cotton Saree");
Assert(cottonSaree.Attributes.Any(a => a.Name == "Colour" && a.IsVariant),
    "Textile Cotton Saree must mark Colour as a variant attribute.");

var cycle = await BusinessTypeSeederService.LoadTemplateAsync("cycle-shop");
var cTypes = new List<ProductType>();
var cCats = new List<Category>();
BusinessTypeSeederService.ApplyTemplate(cycle!, cTypes, cCats);
var generalService = cTypes.First(t => t.Name == "General Service");
Assert(generalService.Unit == "Service" && !generalService.TracksStock,
    "Cycle Shop General Service must use Service unit and must NOT track stock.");

var fancy = await BusinessTypeSeederService.LoadTemplateAsync("fancy-shop");
var fTypes = new List<ProductType>();
var fCats = new List<Category>();
BusinessTypeSeederService.ApplyTemplate(fancy!, fTypes, fCats);
var lipstick = fTypes.First(t => t.Name == "Lipstick");
Assert(lipstick.Attributes.Any(a => a.Name == "Expiry Date" && a.DataType == ProductAttributeDataType.Date),
    "Fancy Shop Lipstick must include Expiry Date with Date data type.");
Assert(fTypes.First(t => t.Name == "Earrings").Unit == "Pair", "Earrings unit must be Pair.");
Assert(fTypes.First(t => t.Name == "Bangles").Unit == "Set", "Bangles unit must be Set.");

var chappal = await BusinessTypeSeederService.LoadTemplateAsync("chappal-shop");
var chTypes = new List<ProductType>();
var chCats = new List<Category>();
BusinessTypeSeederService.ApplyTemplate(chappal!, chTypes, chCats);
var menChappal = chTypes.First(t => t.Name == "Men Chappal");
Assert(menChappal.Unit == "Pair"
    && menChappal.Attributes.Any(a => a.Name == "Size" && a.IsVariant)
    && menChappal.Attributes.Any(a => a.Name == "Size System" && a.DefaultValue == "UK/India"),
    "Chappal Shop Men Chappal must use Pair unit, variant Size, and Size System.");

// 4. Tenant isolation: deactivating/editing Company A does not affect Company B
tTypes[0].IsActive = false;
Assert(cTypes.All(t => t.IsActive), "Deactivating a type in Tenant A must not affect Tenant B.");
Assert(!tTypes.Any(t => t.Name == "General Service") && !cTypes.Any(t => t.Name == "Cotton Saree"),
    "Tenants seeded with different business types must remain isolated.");

if (failures.Count > 0)
{
    Console.Error.WriteLine(string.Join(Environment.NewLine, failures));
    return 1;
}

Console.WriteLine("All BusinessTypeSeedingChecks passed (6 templates, idempotency, unit/stock/variant rules, tenant isolation).");
return 0;
