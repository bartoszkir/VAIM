using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marketplace.Migrations
{
    /// <inheritdoc />
    public partial class AddBundelAI : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Bundles",
                schema: "VAIMDB",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDynamic = table.Column<bool>(type: "bit", nullable: false),
                    ToolTypes = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bundles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BundleArtifacts",
                schema: "VAIMDB",
                columns: table => new
                {
                    BundleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PromptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BundleArtifacts", x => new { x.BundleId, x.PromptId });
                    table.ForeignKey(
                        name: "FK_BundleArtifacts_Bundles_BundleId",
                        column: x => x.BundleId,
                        principalSchema: "VAIMDB",
                        principalTable: "Bundles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BundleArtifacts_Prompts_PromptId",
                        column: x => x.PromptId,
                        principalSchema: "VAIMDB",
                        principalTable: "Prompts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BundleTags",
                schema: "VAIMDB",
                columns: table => new
                {
                    BundleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TagId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BundleTags", x => new { x.BundleId, x.TagId });
                    table.ForeignKey(
                        name: "FK_BundleTags_Bundles_BundleId",
                        column: x => x.BundleId,
                        principalSchema: "VAIMDB",
                        principalTable: "Bundles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BundleTags_Tags_TagId",
                        column: x => x.TagId,
                        principalSchema: "VAIMDB",
                        principalTable: "Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BundleArtifacts_PromptId",
                schema: "VAIMDB",
                table: "BundleArtifacts",
                column: "PromptId");

            migrationBuilder.CreateIndex(
                name: "IX_Bundles_AuthorId",
                schema: "VAIMDB",
                table: "Bundles",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_Bundles_CreatedAt",
                schema: "VAIMDB",
                table: "Bundles",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_BundleTags_TagId",
                schema: "VAIMDB",
                table: "BundleTags",
                column: "TagId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BundleArtifacts",
                schema: "VAIMDB");

            migrationBuilder.DropTable(
                name: "BundleTags",
                schema: "VAIMDB");

            migrationBuilder.DropTable(
                name: "Bundles",
                schema: "VAIMDB");
        }
    }
}
