using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSuiteSM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMobileEditorialSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "MobileEditorialEnabled", table: "StoreSettings", type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<string>(name: "MobileEditorialFirstEyebrow", table: "StoreSettings", type: "character varying(60)", maxLength: 60, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MobileEditorialFirstTitle", table: "StoreSettings", type: "character varying(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MobileEditorialFirstButtonText", table: "StoreSettings", type: "character varying(40)", maxLength: 40, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MobileEditorialFirstLink", table: "StoreSettings", type: "character varying(300)", maxLength: 300, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MobileEditorialFirstImageUrl", table: "StoreSettings", type: "text", nullable: true);
            migrationBuilder.AddColumn<string>(name: "MobileEditorialSecondEyebrow", table: "StoreSettings", type: "character varying(60)", maxLength: 60, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MobileEditorialSecondTitle", table: "StoreSettings", type: "character varying(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MobileEditorialSecondButtonText", table: "StoreSettings", type: "character varying(40)", maxLength: 40, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MobileEditorialSecondLink", table: "StoreSettings", type: "character varying(300)", maxLength: 300, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MobileEditorialSecondImageUrl", table: "StoreSettings", type: "text", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "MobileEditorialEnabled", table: "StoreSettings");
            migrationBuilder.DropColumn(name: "MobileEditorialFirstEyebrow", table: "StoreSettings");
            migrationBuilder.DropColumn(name: "MobileEditorialFirstTitle", table: "StoreSettings");
            migrationBuilder.DropColumn(name: "MobileEditorialFirstButtonText", table: "StoreSettings");
            migrationBuilder.DropColumn(name: "MobileEditorialFirstLink", table: "StoreSettings");
            migrationBuilder.DropColumn(name: "MobileEditorialFirstImageUrl", table: "StoreSettings");
            migrationBuilder.DropColumn(name: "MobileEditorialSecondEyebrow", table: "StoreSettings");
            migrationBuilder.DropColumn(name: "MobileEditorialSecondTitle", table: "StoreSettings");
            migrationBuilder.DropColumn(name: "MobileEditorialSecondButtonText", table: "StoreSettings");
            migrationBuilder.DropColumn(name: "MobileEditorialSecondLink", table: "StoreSettings");
            migrationBuilder.DropColumn(name: "MobileEditorialSecondImageUrl", table: "StoreSettings");
        }
    }
}
