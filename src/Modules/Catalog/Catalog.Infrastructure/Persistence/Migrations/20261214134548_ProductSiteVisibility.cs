using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProductSiteVisibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ExportToSiteOneC",
                schema: "catalog",
                table: "Products",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<short>(
                name: "SiteVisibility",
                schema: "catalog",
                table: "Products",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            // Spec catalog/014 SV-07: every product follows 1C, so nothing on the site changes on deploy.
            migrationBuilder.Sql("""UPDATE catalog."Products" SET "ExportToSiteOneC" = "ExportToSite";""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Without the manual choice the site follows 1C again.
            migrationBuilder.Sql("""UPDATE catalog."Products" SET "ExportToSite" = "ExportToSiteOneC";""");

            migrationBuilder.DropColumn(
                name: "ExportToSiteOneC",
                schema: "catalog",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "SiteVisibility",
                schema: "catalog",
                table: "Products");
        }
    }
}
