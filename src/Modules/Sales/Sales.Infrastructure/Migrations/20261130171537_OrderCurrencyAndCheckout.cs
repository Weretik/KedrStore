using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sales.Infrastructure.Migrations
{
    /// <summary>
    /// Spec sales/010 R-04: an order's currency and the checkout that made it, and the checkout on the idempotency
    /// record. Additive and backward compatible: old orders are UAH without a checkout.
    /// </summary>
    public partial class OrderCurrencyAndCheckout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CheckoutId",
                schema: "sales",
                table: "Orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                schema: "sales",
                table: "Orders",
                type: "character(3)",
                unicode: false,
                fixedLength: true,
                maxLength: 3,
                nullable: false,
                // Every order before spec sales/010 was in hryvnias; the default also keeps the previous release's
                // inserts valid while the two releases overlap.
                defaultValue: "UAH");

            migrationBuilder.AddColumn<Guid>(
                name: "CheckoutId",
                schema: "sales",
                table: "OrderIdempotencyRecords",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CheckoutId",
                schema: "sales",
                table: "Orders",
                column: "CheckoutId",
                filter: "\"CheckoutId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_CheckoutId",
                schema: "sales",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CheckoutId",
                schema: "sales",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Currency",
                schema: "sales",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CheckoutId",
                schema: "sales",
                table: "OrderIdempotencyRecords");
        }
    }
}
