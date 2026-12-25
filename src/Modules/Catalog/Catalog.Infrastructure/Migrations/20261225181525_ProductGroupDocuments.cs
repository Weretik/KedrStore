using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Catalog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProductGroupDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CatalogProductGroupDocumentLists",
                schema: "catalog",
                columns: table => new
                {
                    GroupId = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogProductGroupDocumentLists", x => x.GroupId);
                    table.ForeignKey(
                        name: "FK_CatalogProductGroupDocumentLists_CatalogProductGroups_Group~",
                        column: x => x.GroupId,
                        principalSchema: "catalog",
                        principalTable: "CatalogProductGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CatalogProductGroupDocuments",
                schema: "catalog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GroupId = table.Column<int>(type: "integer", nullable: false),
                    FileId = table.Column<long>(type: "bigint", nullable: false),
                    TitleUk = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TitleRu = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Position = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogProductGroupDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CatalogProductGroupDocuments_CatalogProductGroupDocumentLis~",
                        column: x => x.GroupId,
                        principalSchema: "catalog",
                        principalTable: "CatalogProductGroupDocumentLists",
                        principalColumn: "GroupId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogProductGroupDocuments_GroupId",
                schema: "catalog",
                table: "CatalogProductGroupDocuments",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "UX_CatalogProductGroupDocuments_FileId",
                schema: "catalog",
                table: "CatalogProductGroupDocuments",
                column: "FileId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CatalogProductGroupDocuments",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "CatalogProductGroupDocumentLists",
                schema: "catalog");
        }
    }
}
