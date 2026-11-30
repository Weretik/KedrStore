using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Spec sales/010 R-01, R-02 (ADR-0018): a price type owns its currency. Old types stay in hryvnias except the ones
    /// 1C prices in dollars since 30.11.2026, and every price takes its type's currency. Additive: the previous release
    /// does not read the column, and its prices were all stamped UAH.
    /// </summary>
    public partial class PriceTypeCurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Currency",
                schema: "catalog",
                table: "PriceType",
                type: "character(3)",
                unicode: false,
                fixedLength: true,
                maxLength: 3,
                nullable: false,
                defaultValue: "UAH");

            // «*ОПТ $», «*1 КРУПН ОПТ», «МЕЛКИЙ ОПТ $», «**2 СУПЕР ОПТ», «****5 ЗАКУП», «****4 Кр Дв», «РОЗНИЦА $», «К-$».
            migrationBuilder.Sql("""
                UPDATE catalog."PriceType" SET "Currency" = 'USD' WHERE "Id" IN (1, 3, 4, 6, 7, 8, 12, 14);
                UPDATE catalog."ProductPrices" AS price SET "Currency" = type."Currency"
                FROM catalog."PriceType" AS type
                WHERE price."PriceTypeId" = type."Id" AND price."Currency" <> type."Currency";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The previous release read every price as hryvnias.
            migrationBuilder.Sql("""UPDATE catalog."ProductPrices" SET "Currency" = 'UAH' WHERE "Currency" <> 'UAH';""");
            migrationBuilder.DropColumn(
                name: "Currency",
                schema: "catalog",
                table: "PriceType");
        }
    }
}
