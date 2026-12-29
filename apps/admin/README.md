# store_suite React admin

This React app uses the shared `store_suite API` for Identity sign-in, role/module-aware dashboard access, categories, product types, product-review moderation, customer-photo curation, and stock-alert follow-up. Store and Admin endpoints are grouped by audience in OpenAPI. Inventory, purchasing, sales, finance, settings, users/roles, and other admin workflows are still being migrated; the legacy MVC projects remain until parity is verified, although their Views folders have been removed.

## Run locally

Start the shared ASP.NET Core API from the repository root:

```sh
dotnet run --project src/StoreSuiteSM.Api
```

In another terminal:

```sh
cd apps/admin
npm install
npm run dev
```

The admin app runs on `http://localhost:5174` and proxies `/api` to the shared API at `http://localhost:5275`. Sign-in uses the existing ASP.NET Identity users and role permissions in the shared database. The API does not apply database migrations.
