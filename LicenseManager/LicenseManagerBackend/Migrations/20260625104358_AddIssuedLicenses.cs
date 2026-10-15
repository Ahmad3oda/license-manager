using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Migrations
{
    /// <inheritdoc />
    public partial class AddIssuedLicenses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IssuedLicenses",
                columns: table => new
                {
                    IssuedLicenseId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClientId = table.Column<long>(type: "bigint", nullable: false),
                    SerialNumberId = table.Column<long>(type: "bigint", nullable: false),
                    LicenseRequestId = table.Column<long>(type: "bigint", nullable: false),
                    ActivationKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IssuedLicenseHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IssuedLicenses", x => x.IssuedLicenseId);
                    table.ForeignKey(
                        name: "FK_IssuedLicenses_ClientSerialNumbers_SerialNumberId",
                        column: x => x.SerialNumberId,
                        principalTable: "ClientSerialNumbers",
                        principalColumn: "SerialNumberId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IssuedLicenses_Clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "ClientId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IssuedLicenses_LicenseRequests_LicenseRequestId",
                        column: x => x.LicenseRequestId,
                        principalTable: "LicenseRequests",
                        principalColumn: "LicenseRequestId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IssuedLicenses_ClientId",
                table: "IssuedLicenses",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedLicenses_LicenseRequestId",
                table: "IssuedLicenses",
                column: "LicenseRequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IssuedLicenses_SerialNumberId",
                table: "IssuedLicenses",
                column: "SerialNumberId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IssuedLicenses");
        }
    }
}
