-- Resets the app to a clean slate for testing: wipes all transactional/catalog
-- data, keeps auth (users/roles/permissions), partners, and store config/lookups.
--
-- Kept as-is (not touched):
--   AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserClaims, AspNetRoleClaims,
--   AspNetUserLogins, AspNetUserTokens, RolePermissions   -- logins/roles/permissions
--   Partners                                              -- partner profiles
--   StoreSettings, Categories, ProductTypes,
--   ProductTypeAttributes, ExpenseCategories, Banners      -- store config/lookups
--
-- Wiped (rows deleted, identity counters reset to 1):
--   Sales, SaleItems, SaleEstimations, SaleEstimationItems
--   PurchaseOrders, PurchaseOrderItems, PurchaseOrderPartners
--   PartnerWithdrawals, PartnerSettlements, Expenses
--   OnlineOrders, OnlineOrderItems, ProductReviews, ProductBatches
--   ProductItems, ProductImages, ProductItemAttributeValues,
--   ProductCombos, ProductComboItems, ProductComboItemAlternatives
--
-- Cloudinary-hosted images referenced by ProductImages are NOT deleted from
-- Cloudinary itself - only the database rows pointing at them are removed.
--
-- Run with:
--   PGPASSWORD='Ameer@#123' psql -h localhost -p 5432 -U postgres -d yasatika_sm -f scripts/reset-test-data.sql

BEGIN;

TRUNCATE TABLE
    "Sales", "SaleItems", "SaleEstimations", "SaleEstimationItems",
    "PurchaseOrders", "PurchaseOrderItems", "PurchaseOrderPartners",
    "PartnerWithdrawals", "PartnerSettlements", "Expenses",
    "OnlineOrders", "OnlineOrderItems", "ProductReviews", "ProductBatches",
    "ProductItems", "ProductImages", "ProductItemAttributeValues",
    "ProductCombos", "ProductComboItems", "ProductComboItemAlternatives"
RESTART IDENTITY CASCADE;

COMMIT;
