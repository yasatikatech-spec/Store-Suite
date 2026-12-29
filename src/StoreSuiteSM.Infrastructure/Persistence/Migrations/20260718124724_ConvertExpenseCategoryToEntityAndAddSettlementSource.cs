using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConvertExpenseCategoryToEntityAndAddSettlementSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Category",
                table: "Expenses",
                newName: "CategoryId");

            migrationBuilder.AddColumn<int>(
                name: "Source",
                table: "PartnerSettlements",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ExpenseCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseCategories", x => x.Id);
                });

            // Seed the fixed categories the old enum used to represent, with explicit IDs matching
            // its ordinal values (Travel=0 ... Miscellaneous=6). The Category->CategoryId rename
            // above preserved every existing Expense row's integer value as-is, so seeding these
            // same IDs makes the FK added below resolve correctly with zero data loss — no separate
            // UPDATE/backfill step needed.
            migrationBuilder.Sql(@"
                INSERT INTO ""ExpenseCategories"" (""Id"", ""Name"", ""IsActive"", ""CreatedAt"") VALUES
                (0, 'Travel', true, now()),
                (1, 'Electricity', true, now()),
                (2, 'Website Service Charge', true, now()),
                (3, 'Rent', true, now()),
                (4, 'Salaries', true, now()),
                (5, 'Marketing', true, now()),
                (6, 'Miscellaneous', true, now());

                SELECT setval(pg_get_serial_sequence('""ExpenseCategories""', 'Id'), 6, true);
            ");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_CategoryId",
                table: "Expenses",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseCategories_Name",
                table: "ExpenseCategories",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Expenses_ExpenseCategories_CategoryId",
                table: "Expenses",
                column: "CategoryId",
                principalTable: "ExpenseCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Expenses_ExpenseCategories_CategoryId",
                table: "Expenses");

            migrationBuilder.DropTable(
                name: "ExpenseCategories");

            migrationBuilder.DropIndex(
                name: "IX_Expenses_CategoryId",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "PartnerSettlements");

            migrationBuilder.RenameColumn(
                name: "CategoryId",
                table: "Expenses",
                newName: "Category");
        }
    }
}
