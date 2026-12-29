using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDynamicProductTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // --- New tables for dynamic product types ---
            migrationBuilder.CreateTable(
                name: "ProductTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductTypeAttributes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductTypeId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DataType = table.Column<int>(type: "integer", nullable: false),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductTypeAttributes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductTypeAttributes_ProductTypes_ProductTypeId",
                        column: x => x.ProductTypeId,
                        principalTable: "ProductTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductItemAttributeValues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductItemId = table.Column<int>(type: "integer", nullable: false),
                    ProductTypeAttributeId = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductItemAttributeValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductItemAttributeValues_ProductItems_ProductItemId",
                        column: x => x.ProductItemId,
                        principalTable: "ProductItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductItemAttributeValues_ProductTypeAttributes_ProductTyp~",
                        column: x => x.ProductTypeAttributeId,
                        principalTable: "ProductTypeAttributes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductTypes_Name",
                table: "ProductTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductTypeAttributes_ProductTypeId",
                table: "ProductTypeAttributes",
                column: "ProductTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductItemAttributeValues_ProductItemId",
                table: "ProductItemAttributeValues",
                column: "ProductItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductItemAttributeValues_ProductTypeAttributeId",
                table: "ProductItemAttributeValues",
                column: "ProductTypeAttributeId");

            // --- Seed the two existing types + their attribute definitions ---
            migrationBuilder.InsertData(
                table: "ProductTypes",
                columns: new[] { "Name", "IsActive", "CreatedAt" },
                values: new object[,]
                {
                    { "Dress", true, DateTime.UtcNow },
                    { "Jewels", true, DateTime.UtcNow }
                });

            migrationBuilder.Sql(@"
                INSERT INTO ""ProductTypeAttributes"" (""ProductTypeId"", ""Name"", ""DataType"", ""IsRequired"", ""DisplayOrder"", ""CreatedAt"")
                SELECT ""Id"", 'Size', 0, false, 0, now() FROM ""ProductTypes"" WHERE ""Name"" = 'Dress'
                UNION ALL
                SELECT ""Id"", 'Color', 0, false, 1, now() FROM ""ProductTypes"" WHERE ""Name"" = 'Dress'
                UNION ALL
                SELECT ""Id"", 'Fabric', 0, false, 2, now() FROM ""ProductTypes"" WHERE ""Name"" = 'Dress'
                UNION ALL
                SELECT ""Id"", 'Material', 0, false, 0, now() FROM ""ProductTypes"" WHERE ""Name"" = 'Jewels'
                UNION ALL
                SELECT ""Id"", 'Weight', 1, false, 1, now() FROM ""ProductTypes"" WHERE ""Name"" = 'Jewels'
                UNION ALL
                SELECT ""Id"", 'Purity', 0, false, 2, now() FROM ""ProductTypes"" WHERE ""Name"" = 'Jewels';
            ");

            // --- Add the new FK column (nullable for now) and backfill from the old enum column ---
            migrationBuilder.AddColumn<int>(
                name: "ProductTypeId",
                table: "Categories",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductTypeId",
                table: "ProductItems",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(@"
                UPDATE ""Categories"" c
                SET ""ProductTypeId"" = pt.""Id""
                FROM ""ProductTypes"" pt
                WHERE (c.""ProductType"" = 0 AND pt.""Name"" = 'Dress')
                   OR (c.""ProductType"" = 1 AND pt.""Name"" = 'Jewels');
            ");

            migrationBuilder.Sql(@"
                UPDATE ""ProductItems"" p
                SET ""ProductTypeId"" = pt.""Id""
                FROM ""ProductTypes"" pt
                WHERE (p.""ProductType"" = 0 AND pt.""Name"" = 'Dress')
                   OR (p.""ProductType"" = 1 AND pt.""Name"" = 'Jewels');
            ");

            // --- Backfill ProductItemAttributeValues from the legacy Size/Color/Fabric/Material/Weight/Purity columns ---
            migrationBuilder.Sql(@"
                INSERT INTO ""ProductItemAttributeValues"" (""ProductItemId"", ""ProductTypeAttributeId"", ""Value"", ""CreatedAt"")
                SELECT p.""Id"", pta.""Id"", p.""Size"", now()
                FROM ""ProductItems"" p
                JOIN ""ProductTypes"" pt ON pt.""Name"" = 'Dress' AND p.""ProductType"" = 0
                JOIN ""ProductTypeAttributes"" pta ON pta.""ProductTypeId"" = pt.""Id"" AND pta.""Name"" = 'Size'
                WHERE p.""Size"" IS NOT NULL;
            ");

            migrationBuilder.Sql(@"
                INSERT INTO ""ProductItemAttributeValues"" (""ProductItemId"", ""ProductTypeAttributeId"", ""Value"", ""CreatedAt"")
                SELECT p.""Id"", pta.""Id"", p.""Color"", now()
                FROM ""ProductItems"" p
                JOIN ""ProductTypes"" pt ON pt.""Name"" = 'Dress' AND p.""ProductType"" = 0
                JOIN ""ProductTypeAttributes"" pta ON pta.""ProductTypeId"" = pt.""Id"" AND pta.""Name"" = 'Color'
                WHERE p.""Color"" IS NOT NULL;
            ");

            migrationBuilder.Sql(@"
                INSERT INTO ""ProductItemAttributeValues"" (""ProductItemId"", ""ProductTypeAttributeId"", ""Value"", ""CreatedAt"")
                SELECT p.""Id"", pta.""Id"", p.""Fabric"", now()
                FROM ""ProductItems"" p
                JOIN ""ProductTypes"" pt ON pt.""Name"" = 'Dress' AND p.""ProductType"" = 0
                JOIN ""ProductTypeAttributes"" pta ON pta.""ProductTypeId"" = pt.""Id"" AND pta.""Name"" = 'Fabric'
                WHERE p.""Fabric"" IS NOT NULL;
            ");

            migrationBuilder.Sql(@"
                INSERT INTO ""ProductItemAttributeValues"" (""ProductItemId"", ""ProductTypeAttributeId"", ""Value"", ""CreatedAt"")
                SELECT p.""Id"", pta.""Id"", p.""Material"", now()
                FROM ""ProductItems"" p
                JOIN ""ProductTypes"" pt ON pt.""Name"" = 'Jewels' AND p.""ProductType"" = 1
                JOIN ""ProductTypeAttributes"" pta ON pta.""ProductTypeId"" = pt.""Id"" AND pta.""Name"" = 'Material'
                WHERE p.""Material"" IS NOT NULL;
            ");

            migrationBuilder.Sql(@"
                INSERT INTO ""ProductItemAttributeValues"" (""ProductItemId"", ""ProductTypeAttributeId"", ""Value"", ""CreatedAt"")
                SELECT p.""Id"", pta.""Id"", p.""Weight""::text, now()
                FROM ""ProductItems"" p
                JOIN ""ProductTypes"" pt ON pt.""Name"" = 'Jewels' AND p.""ProductType"" = 1
                JOIN ""ProductTypeAttributes"" pta ON pta.""ProductTypeId"" = pt.""Id"" AND pta.""Name"" = 'Weight'
                WHERE p.""Weight"" IS NOT NULL;
            ");

            migrationBuilder.Sql(@"
                INSERT INTO ""ProductItemAttributeValues"" (""ProductItemId"", ""ProductTypeAttributeId"", ""Value"", ""CreatedAt"")
                SELECT p.""Id"", pta.""Id"", p.""Purity"", now()
                FROM ""ProductItems"" p
                JOIN ""ProductTypes"" pt ON pt.""Name"" = 'Jewels' AND p.""ProductType"" = 1
                JOIN ""ProductTypeAttributes"" pta ON pta.""ProductTypeId"" = pt.""Id"" AND pta.""Name"" = 'Purity'
                WHERE p.""Purity"" IS NOT NULL;
            ");

            // --- Now that ProductTypeId is backfilled, make it required and wire up the FK ---
            migrationBuilder.AlterColumn<int>(
                name: "ProductTypeId",
                table: "Categories",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ProductTypeId",
                table: "ProductItems",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            // The old int enum columns are now fully redundant with ProductTypeId (zero unique information) — safe to drop.
            // Size/Color/Fabric/Material/Weight/Purity are intentionally KEPT (unmapped, inert) as a data-safety net;
            // they can be dropped in a later migration once the new attribute data has been verified.
            migrationBuilder.DropColumn(
                name: "ProductType",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "ProductType",
                table: "ProductItems");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_ProductTypeId",
                table: "Categories",
                column: "ProductTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductItems_ProductTypeId",
                table: "ProductItems",
                column: "ProductTypeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Categories_ProductTypes_ProductTypeId",
                table: "Categories",
                column: "ProductTypeId",
                principalTable: "ProductTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductItems_ProductTypes_ProductTypeId",
                table: "ProductItems",
                column: "ProductTypeId",
                principalTable: "ProductTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Categories_ProductTypes_ProductTypeId",
                table: "Categories");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductItems_ProductTypes_ProductTypeId",
                table: "ProductItems");

            migrationBuilder.AddColumn<int>(
                name: "ProductType",
                table: "Categories",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ProductType",
                table: "ProductItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(@"
                UPDATE ""Categories"" c
                SET ""ProductType"" = CASE pt.""Name"" WHEN 'Dress' THEN 0 WHEN 'Jewels' THEN 1 ELSE 0 END
                FROM ""ProductTypes"" pt
                WHERE c.""ProductTypeId"" = pt.""Id"";
            ");

            migrationBuilder.Sql(@"
                UPDATE ""ProductItems"" p
                SET ""ProductType"" = CASE pt.""Name"" WHEN 'Dress' THEN 0 WHEN 'Jewels' THEN 1 ELSE 0 END
                FROM ""ProductTypes"" pt
                WHERE p.""ProductTypeId"" = pt.""Id"";
            ");

            migrationBuilder.DropIndex(
                name: "IX_Categories_ProductTypeId",
                table: "Categories");

            migrationBuilder.DropIndex(
                name: "IX_ProductItems_ProductTypeId",
                table: "ProductItems");

            migrationBuilder.DropColumn(
                name: "ProductTypeId",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "ProductTypeId",
                table: "ProductItems");

            migrationBuilder.DropTable(
                name: "ProductItemAttributeValues");

            migrationBuilder.DropTable(
                name: "ProductTypeAttributes");

            migrationBuilder.DropTable(
                name: "ProductTypes");
        }
    }
}
