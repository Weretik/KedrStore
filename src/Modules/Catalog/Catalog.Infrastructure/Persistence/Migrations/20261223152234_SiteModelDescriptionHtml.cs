using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Spec catalog/007 R-07: a model description gets HTML. Every saved plain text is copied into it: escaped, a blank
    /// line starts a paragraph, a line break stays one. The plain text itself does not change, so the previous release
    /// keeps showing it.
    /// </summary>
    public partial class SiteModelDescriptionHtml : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "catalog",
                table: "CatalogProductGroupTexts",
                type: "character varying(20000)",
                maxLength: 20000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(8000)",
                oldMaxLength: 8000);

            migrationBuilder.AddColumn<string>(
                name: "DescriptionHtml",
                schema: "catalog",
                table: "CatalogProductGroupTexts",
                type: "character varying(20000)",
                maxLength: 20000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE catalog."CatalogProductGroupTexts"
                SET "DescriptionHtml" = '<p>' || replace(regexp_replace(
                    replace(replace(replace(replace(btrim("Description", E' \t\r\n'),
                        E'\r\n', E'\n'), '&', '&amp;'), '<', '&lt;'), '>', '&gt;'),
                    E'\n\\s*\n', '</p><p>', 'g'), E'\n', '<br>') || '</p>'
                WHERE btrim("Description", E' \t\r\n') <> '';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DescriptionHtml",
                schema: "catalog",
                table: "CatalogProductGroupTexts");

            // The previous release allows 8000 characters.
            migrationBuilder.Sql("""
                UPDATE catalog."CatalogProductGroupTexts" SET "Description" = left("Description", 8000)
                WHERE length("Description") > 8000;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "catalog",
                table: "CatalogProductGroupTexts",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20000)",
                oldMaxLength: 20000);
        }
    }
}
