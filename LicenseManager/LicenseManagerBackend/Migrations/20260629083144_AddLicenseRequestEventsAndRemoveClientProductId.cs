using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Migrations
{
    /// <inheritdoc />
    public partial class AddLicenseRequestEventsAndRemoveClientProductId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

            migrationBuilder.CreateTable(
                name: "LicenseRequestEvents",
                columns: table => new
                {
                    EventId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LicenseRequestId = table.Column<long>(type: "bigint", nullable: false),
                    EventDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OldStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NewStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ActorRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LicenseRequestEvents", x => x.EventId);
                    table.ForeignKey(
                        name: "FK_LicenseRequestEvents_LicenseRequests_LicenseRequestId",
                        column: x => x.LicenseRequestId,
                        principalTable: "LicenseRequests",
                        principalColumn: "LicenseRequestId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LicenseRequestEvents_LicenseRequestId",
                table: "LicenseRequestEvents",
                column: "LicenseRequestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LicenseRequestEvents");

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
    }
}
