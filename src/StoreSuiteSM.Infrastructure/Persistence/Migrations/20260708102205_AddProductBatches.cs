using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SaleItems_ProductItems_ProductItemId",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "CostPrice",
                table: "ProductItems");

            migrationBuilder.DropColumn(
                name: "QuantityInStock",
                table: "ProductItems");

            migrationBuilder.DropColumn(
                name: "UnitPrice",
                table: "ProductItems");

            migrationBuilder.RenameColumn(
                name: "ProductItemId",
                table: "SaleItems",
                newName: "ProductBatchId");

            migrationBuilder.RenameIndex(
                name: "IX_SaleItems_ProductItemId",
                table: "SaleItems",
                newName: "IX_SaleItems_ProductBatchId");

            migrationBuilder.CreateTable(
                name: "ProductBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductItemId = table.Column<int>(type: "integer", nullable: false),
                    PurchaseOrderItemId = table.Column<int>(type: "integer", nullable: false),
                    BatchNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    QuantityPurchased = table.Column<int>(type: "integer", nullable: false),
                    QuantityRemaining = table.Column<int>(type: "integer", nullable: false),
                    CostPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PurchaseDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductBatches_ProductItems_ProductItemId",
                        column: x => x.ProductItemId,
                        principalTable: "ProductItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductBatches_PurchaseOrderItems_PurchaseOrderItemId",
                        column: x => x.PurchaseOrderItemId,
                        principalTable: "PurchaseOrderItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductBatches_ProductItemId",
                table: "ProductBatches",
                column: "ProductItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductBatches_PurchaseOrderItemId",
                table: "ProductBatches",
                column: "PurchaseOrderItemId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleItems_ProductBatches_ProductBatchId",
                table: "SaleItems",
                column: "ProductBatchId",
                principalTable: "ProductBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SaleItems_ProductBatches_ProductBatchId",
                table: "SaleItems");

            migrationBuilder.DropTable(
                name: "ProductBatches");

            migrationBuilder.RenameColumn(
                name: "ProductBatchId",
                table: "SaleItems",
                newName: "ProductItemId");

            migrationBuilder.RenameIndex(
                name: "IX_SaleItems_ProductBatchId",
                table: "SaleItems",
                newName: "IX_SaleItems_ProductItemId");

            migrationBuilder.AddColumn<decimal>(
                name: "CostPrice",
                table: "ProductItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "QuantityInStock",
                table: "ProductItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitPrice",
                table: "ProductItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleItems_ProductItems_ProductItemId",
                table: "SaleItems",
                column: "ProductItemId",
                principalTable: "ProductItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
