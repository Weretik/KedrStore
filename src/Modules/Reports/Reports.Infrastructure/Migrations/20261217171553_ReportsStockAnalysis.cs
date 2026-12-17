using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Reports.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReportsStockAnalysis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CodeLinks",
                schema: "reports",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    NameKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    NotProduct = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodeLinks", x => x.Id);
                    table.CheckConstraint("CK_CodeLinks_CodeOrNotProduct", "\"NotProduct\" OR \"Code\" IS NOT NULL");
                });

            migrationBuilder.CreateTable(
                name: "HiddenStockCodes",
                schema: "reports",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HiddenStockCodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StockMonths",
                schema: "reports",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Month = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodTo = table.Column<DateOnly>(type: "date", nullable: false),
                    IsPartial = table.Column<bool>(type: "boolean", nullable: false),
                    SourceName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    SkippedRows = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockMonths", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StockUploads",
                schema: "reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    FileName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FinishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Result = table.Column<string>(type: "jsonb", nullable: true),
                    Content = table.Column<byte[]>(type: "bytea", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockUploads", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StockRows",
                schema: "reports",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Month = table.Column<DateOnly>(type: "date", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Group = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Start = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    In = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    Out = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    End = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    StockMonthId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockRows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockRows_StockMonths_StockMonthId",
                        column: x => x.StockMonthId,
                        principalSchema: "reports",
                        principalTable: "StockMonths",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CodeLinks_NameKey",
                schema: "reports",
                table: "CodeLinks",
                column: "NameKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HiddenStockCodes_Code",
                schema: "reports",
                table: "HiddenStockCodes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockMonths_Month",
                schema: "reports",
                table: "StockMonths",
                column: "Month",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockRows_Code_Month",
                schema: "reports",
                table: "StockRows",
                columns: new[] { "Code", "Month" });

            migrationBuilder.CreateIndex(
                name: "IX_StockRows_Month",
                schema: "reports",
                table: "StockRows",
                column: "Month");

            migrationBuilder.CreateIndex(
                name: "IX_StockRows_StockMonthId",
                schema: "reports",
                table: "StockRows",
                column: "StockMonthId");

            migrationBuilder.CreateIndex(
                name: "IX_StockUploads_CreatedAt",
                schema: "reports",
                table: "StockUploads",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_StockUploads_Status_CreatedAt",
                schema: "reports",
                table: "StockUploads",
                columns: new[] { "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CodeLinks",
                schema: "reports");

            migrationBuilder.DropTable(
                name: "HiddenStockCodes",
                schema: "reports");

            migrationBuilder.DropTable(
                name: "StockRows",
                schema: "reports");

            migrationBuilder.DropTable(
                name: "StockUploads",
                schema: "reports");

            migrationBuilder.DropTable(
                name: "StockMonths",
                schema: "reports");
        }
    }
}
