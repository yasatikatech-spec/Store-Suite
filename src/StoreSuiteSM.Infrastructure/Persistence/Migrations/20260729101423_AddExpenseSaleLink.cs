using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExpenseSaleLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SaleId",
                table: "Expenses",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_SaleId",
                table: "Expenses",
                column: "SaleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Expenses_Sales_SaleId",
                table: "Expenses",
                column: "SaleId",
                principalTable: "Sales",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Expenses_Sales_SaleId",
                table: "Expenses");

            migrationBuilder.DropIndex(
                name: "IX_Expenses_SaleId",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "SaleId",
                table: "Expenses");
        }
    }
}
