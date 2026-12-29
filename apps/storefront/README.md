# store_suite React storefront

This React client uses the shared `store_suite API` for the curated home page, catalog search/filter/sort/paging, product details and variants, current offers, combo browsing and checkout, approved reviews and review submission, restock notifications, a session cart and wishlist, checkout, contact/about content, and customer-photo submission/wall. The API OpenAPI document labels endpoints by audience. The broader MVC-to-React migration is ongoing; the legacy MVC projects remain until all workflows are migrated and parity is verified, although their Views folders have been removed.

## Run locally

Start the shared ASP.NET Core API:

```sh
dotnet run --project src/StoreSuiteSM.Api
```

In Development, the API reuses `ConnectionStrings:DefaultConnection` from `storesuite/appsettings.json` when no connection string is otherwise configured. For other environments, configure `ConnectionStrings__DefaultConnection` with the same value used by the existing MVC apps. The API registers the existing `ApplicationDbContext` through `AddInfrastructure`; it does not create a new database or apply migrations.

In another terminal:

```sh
cd apps/storefront
npm install
npm run dev
```

Vite runs on `http://localhost:5173` and proxies `/api` requests to the API at `http://localhost:5275`. The API OpenAPI document is available at `http://localhost:5275/openapi/v1.json` in Development. `npm run build` creates the production client bundle.
