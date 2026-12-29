using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeHeroContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HeroButtonLink",
                table: "StoreSettings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HeroButtonText",
                table: "StoreSettings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HeroEyebrow",
                table: "StoreSettings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HeroHeadline",
                table: "StoreSettings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HeroImageUrl",
                table: "StoreSettings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HeroSubtext",
                table: "StoreSettings",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HeroButtonLink",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "HeroButtonText",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "HeroEyebrow",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "HeroHeadline",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "HeroImageUrl",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "HeroSubtext",
                table: "StoreSettings");
        }
    }
}
