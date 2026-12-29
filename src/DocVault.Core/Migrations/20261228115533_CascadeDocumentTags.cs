using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocVault.Core.Migrations
{
    /// <inheritdoc />
    public partial class CascadeDocumentTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DocumentTags_Documents_DocumentsId",
                table: "DocumentTags");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentTags_Tags_TagsId",
                table: "DocumentTags");

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentTags_Documents_DocumentsId",
                table: "DocumentTags",
                column: "DocumentsId",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentTags_Tags_TagsId",
                table: "DocumentTags",
                column: "TagsId",
                principalTable: "Tags",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DocumentTags_Documents_DocumentsId",
                table: "DocumentTags");

            migrationBuilder.DropForeignKey(
                name: "FK_DocumentTags_Tags_TagsId",
                table: "DocumentTags");

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentTags_Documents_DocumentsId",
                table: "DocumentTags",
                column: "DocumentsId",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentTags_Tags_TagsId",
                table: "DocumentTags",
                column: "TagsId",
                principalTable: "Tags",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
