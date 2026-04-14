using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marketplace.Migrations
{
    /// <inheritdoc />
    public partial class ToolTypesToJsonArray : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ToolType",
                schema: "VAIMDB",
                table: "Prompts");

            migrationBuilder.AddColumn<string>(
                name: "ToolTypes",
                schema: "VAIMDB",
                table: "Prompts",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ToolTypes",
                schema: "VAIMDB",
                table: "Prompts");

            migrationBuilder.AddColumn<string>(
                name: "ToolType",
                schema: "VAIMDB",
                table: "Prompts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");
        }
    }
}
