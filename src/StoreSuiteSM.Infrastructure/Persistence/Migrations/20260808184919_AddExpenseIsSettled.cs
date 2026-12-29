using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExpenseIsSettled : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSettled",
                table: "Expenses",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSettled",
                table: "Expenses");
        }
    }
}
