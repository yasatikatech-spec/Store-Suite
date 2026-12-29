using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseOrderPartnerNewAmount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "NewAmount",
                table: "PurchaseOrderPartners",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Backfill existing shares as fully "new capital" — the only funding source the app
            // tracked before this column existed — so historical Invested/Balance figures don't
            // change under this migration.
            migrationBuilder.Sql(@"
                UPDATE ""PurchaseOrderPartners"" pp
                SET ""NewAmount"" = COALESCE(totals.total, 0) * pp.""SharePercentage"" / 100
                FROM (
                    SELECT ""PurchaseOrderId"", SUM(""Quantity"" * ""UnitCost"") AS total
                    FROM ""PurchaseOrderItems""
                    GROUP BY ""PurchaseOrderId""
                ) AS totals
                WHERE pp.""PurchaseOrderId"" = totals.""PurchaseOrderId"";
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NewAmount",
                table: "PurchaseOrderPartners");
        }
    }
}
