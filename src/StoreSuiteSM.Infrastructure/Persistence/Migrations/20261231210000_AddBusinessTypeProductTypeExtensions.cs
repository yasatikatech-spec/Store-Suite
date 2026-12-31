using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessTypeProductTypeExtensions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowsDecimalQuantity",
                table: "ProductTypes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "TracksStock",
                table: "ProductTypes",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "ProductTypes",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Piece");

            migrationBuilder.AddColumn<bool>(
                name: "IsVariant",
                table: "ProductTypeAttributes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<decimal>(name: "Quantity", table: "OnlineOrderItems", type: "numeric", nullable: false, oldClrType: typeof(int), oldType: "integer");
            migrationBuilder.AlterColumn<decimal>(name: "QuantityPurchased", table: "ProductBatches", type: "numeric", nullable: false, oldClrType: typeof(int), oldType: "integer");
            migrationBuilder.AlterColumn<decimal>(name: "QuantityRemaining", table: "ProductBatches", type: "numeric", nullable: false, oldClrType: typeof(int), oldType: "integer");
            migrationBuilder.AlterColumn<decimal>(name: "Quantity", table: "ProductComboItems", type: "numeric", nullable: false, oldClrType: typeof(int), oldType: "integer");
            migrationBuilder.AlterColumn<decimal>(name: "Quantity", table: "PurchaseOrderItems", type: "numeric", nullable: false, oldClrType: typeof(int), oldType: "integer");
            migrationBuilder.AlterColumn<decimal>(name: "Quantity", table: "PurchaseReturnItems", type: "numeric", nullable: false, oldClrType: typeof(int), oldType: "integer");
            migrationBuilder.AlterColumn<decimal>(name: "Quantity", table: "SaleEstimationItems", type: "numeric", nullable: false, oldClrType: typeof(int), oldType: "integer");
            migrationBuilder.AlterColumn<decimal>(name: "Quantity", table: "SaleItems", type: "numeric", nullable: false, oldClrType: typeof(int), oldType: "integer");
            migrationBuilder.AlterColumn<decimal>(name: "Quantity", table: "SaleReturnItems", type: "numeric", nullable: false, oldClrType: typeof(int), oldType: "integer");
            migrationBuilder.AlterColumn<decimal>(name: "QuantityDelta", table: "StockCorrections", type: "numeric", nullable: false, oldClrType: typeof(int), oldType: "integer");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "AllowsDecimalQuantity", table: "ProductTypes");
            migrationBuilder.DropColumn(name: "TracksStock", table: "ProductTypes");
            migrationBuilder.DropColumn(name: "Unit", table: "ProductTypes");
            migrationBuilder.DropColumn(name: "IsVariant", table: "ProductTypeAttributes");
        }
    }
}
