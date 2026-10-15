using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Migrations
{
    /// <inheritdoc />
    public partial class AddProductIdToClient : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ProductId",
                table: "Clients",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "IX_Clients_ProductId",
                table: "Clients",
                column: "ProductId");

            migrationBuilder.AddForeignKey(
                name: "FK_Clients_Products_ProductId",
                table: "Clients",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "ProductId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clients_Products_ProductId",
                table: "Clients");

            migrationBuilder.DropIndex(
                name: "IX_Clients_ProductId",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "ProductId",
                table: "Clients");
        }
    }
}
