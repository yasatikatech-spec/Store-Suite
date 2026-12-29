using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SyncStorefrontPriceWithLatestBatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Storefront price used to be a separate manually-typed field, disconnected from the
            // selling price actually entered when receiving stock — this brings existing products
            // in line with the new behavior (PurchaseOrderService.ReceiveAsync keeps them in sync
            // going forward) by setting each product's price to its most recently received batch.
            migrationBuilder.Sql(@"
                UPDATE ""ProductItems"" p
                SET ""StorefrontPrice"" = latest.""UnitPrice""
                FROM (
                    SELECT DISTINCT ON (""ProductItemId"") ""ProductItemId"", ""UnitPrice""
                    FROM ""ProductBatches""
                    ORDER BY ""ProductItemId"", ""PurchaseDate"" DESC, ""Id"" DESC
                ) AS latest
                WHERE p.""Id"" = latest.""ProductItemId"";
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Not reversible — the prior manually-entered values aren't recoverable.
        }
    }
}
