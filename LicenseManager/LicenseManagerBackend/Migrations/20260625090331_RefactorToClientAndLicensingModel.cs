using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Migrations
{
    /// <inheritdoc />
    public partial class RefactorToClientAndLicensingModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Customers",
                newName: "Clients");

            migrationBuilder.RenameColumn(
                name: "CustomerId",
                table: "Clients",
                newName: "ClientId");

            migrationBuilder.RenameColumn(
                name: "CustomerName",
                table: "Clients",
                newName: "ClientName");

            migrationBuilder.RenameColumn(
                name: "CustomerCode",
                table: "Clients",
                newName: "ClientCode");

            migrationBuilder.RenameIndex(
                name: "IX_Customers_CustomerCode",
                table: "Clients",
                newName: "IX_Clients_ClientCode");

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Clients",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    ProductId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ProductCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.ProductId);
                });

            migrationBuilder.CreateTable(
                name: "ClientSerialNumbers",
                columns: table => new
                {
                    SerialNumberId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClientId = table.Column<long>(type: "bigint", nullable: false),
                    ProductId = table.Column<long>(type: "bigint", nullable: false),
                    SerialNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SerialStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClientSerialNumbers", x => x.SerialNumberId);
                    table.ForeignKey(
                        name: "FK_ClientSerialNumbers_Clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "ClientId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClientSerialNumbers_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LicenseRequests",
                columns: table => new
                {
                    LicenseRequestId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ClientId = table.Column<long>(type: "bigint", nullable: false),
                    SerialNumberId = table.Column<long>(type: "bigint", nullable: false),
                    RequestSource = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RequestType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MachineFingerprintHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LicenseRequests", x => x.LicenseRequestId);
                    table.ForeignKey(
                        name: "FK_LicenseRequests_ClientSerialNumbers_SerialNumberId",
                        column: x => x.SerialNumberId,
                        principalTable: "ClientSerialNumbers",
                        principalColumn: "SerialNumberId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LicenseRequests_Clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "ClientId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Index renamed above

            migrationBuilder.CreateIndex(
                name: "IX_ClientSerialNumbers_ClientId",
                table: "ClientSerialNumbers",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_ClientSerialNumbers_ProductId",
                table: "ClientSerialNumbers",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ClientSerialNumbers_SerialNumber",
                table: "ClientSerialNumbers",
                column: "SerialNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LicenseRequests_ClientId",
                table: "LicenseRequests",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_LicenseRequests_RequestCode",
                table: "LicenseRequests",
                column: "RequestCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LicenseRequests_SerialNumberId",
                table: "LicenseRequests",
                column: "SerialNumberId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_ProductCode",
                table: "Products",
                column: "ProductCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LicenseRequests");

            migrationBuilder.DropTable(
                name: "ClientSerialNumbers");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Clients");

            migrationBuilder.RenameIndex(
                name: "IX_Clients_ClientCode",
                table: "Clients",
                newName: "IX_Customers_CustomerCode");

            migrationBuilder.RenameColumn(
                name: "ClientCode",
                table: "Clients",
                newName: "CustomerCode");

            migrationBuilder.RenameColumn(
                name: "ClientName",
                table: "Clients",
                newName: "CustomerName");

            migrationBuilder.RenameColumn(
                name: "ClientId",
                table: "Clients",
                newName: "CustomerId");

            migrationBuilder.RenameTable(
                name: "Clients",
                newName: "Customers");

            migrationBuilder.DropTable(
                name: "Products");
        }
    }
}
