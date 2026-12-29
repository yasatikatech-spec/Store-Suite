using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductTypeToCategoryAndProductItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Color",
                table: "ProductItems",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Fabric",
                table: "ProductItems",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Material",
                table: "ProductItems",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductType",
                table: "ProductItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Purity",
                table: "ProductItems",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Size",
                table: "ProductItems",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Weight",
                table: "ProductItems",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductType",
                table: "Categories",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Color",
                table: "ProductItems");

            migrationBuilder.DropColumn(
                name: "Fabric",
                table: "ProductItems");

            migrationBuilder.DropColumn(
                name: "Material",
                table: "ProductItems");

            migrationBuilder.DropColumn(
                name: "ProductType",
                table: "ProductItems");

            migrationBuilder.DropColumn(
                name: "Purity",
                table: "ProductItems");

            migrationBuilder.DropColumn(
                name: "Size",
                table: "ProductItems");

            migrationBuilder.DropColumn(
                name: "Weight",
                table: "ProductItems");

            migrationBuilder.DropColumn(
                name: "ProductType",
                table: "Categories");
        }
    }
}
