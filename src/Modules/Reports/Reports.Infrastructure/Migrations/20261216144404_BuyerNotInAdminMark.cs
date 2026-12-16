using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reports.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BuyerNotInAdminMark : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "TargetName",
                schema: "reports",
                table: "NameLinks",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<string>(
                name: "TargetCode",
                schema: "reports",
                table: "NameLinks",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AddColumn<bool>(
                name: "NotInAdmin",
                schema: "reports",
                table: "NameLinks",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_NameLinks_TargetOrMark",
                schema: "reports",
                table: "NameLinks",
                sql: "\"NotInAdmin\" OR (\"TargetCode\" IS NOT NULL AND \"TargetName\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_NameLinks_TargetOrMark",
                schema: "reports",
                table: "NameLinks");

            migrationBuilder.DropColumn(
                name: "NotInAdmin",
                schema: "reports",
                table: "NameLinks");

            migrationBuilder.AlterColumn<string>(
                name: "TargetName",
                schema: "reports",
                table: "NameLinks",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TargetCode",
                schema: "reports",
                table: "NameLinks",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);
        }
    }
}
