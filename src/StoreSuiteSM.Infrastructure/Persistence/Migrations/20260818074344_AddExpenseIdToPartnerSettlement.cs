using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExpenseIdToPartnerSettlement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ExpenseId",
                table: "PartnerSettlements",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PartnerSettlements_ExpenseId",
                table: "PartnerSettlements",
                column: "ExpenseId");

            migrationBuilder.AddForeignKey(
                name: "FK_PartnerSettlements_Expenses_ExpenseId",
                table: "PartnerSettlements",
                column: "ExpenseId",
                principalTable: "Expenses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PartnerSettlements_Expenses_ExpenseId",
                table: "PartnerSettlements");

            migrationBuilder.DropIndex(
                name: "IX_PartnerSettlements_ExpenseId",
                table: "PartnerSettlements");

            migrationBuilder.DropColumn(
                name: "ExpenseId",
                table: "PartnerSettlements");
        }
    }
}
