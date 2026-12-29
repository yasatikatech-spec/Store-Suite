using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleReturnNewItemsTotal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "NewItemsTotal",
                table: "SaleReturns",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NewItemsTotal",
                table: "SaleReturns");
        }
    }
}
