using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Migrations
{
    /// <inheritdoc />
    public partial class AddMachineFingerprintAndExpiry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClientSerialNumbers_ClientId",
                table: "ClientSerialNumbers");

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiryDate",
                table: "IssuedLicenses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MachineFingerprintHash",
                table: "ClientSerialNumbers",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE [ClientSerialNumbers] SET [MachineFingerprintHash] = CAST([SerialNumberId] AS nvarchar(255))");

            migrationBuilder.CreateIndex(
                name: "IX_ClientSerialNumbers_ClientId_ProductId_MachineFingerprintHash",
                table: "ClientSerialNumbers",
                columns: new[] { "ClientId", "ProductId", "MachineFingerprintHash" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClientSerialNumbers_ClientId_ProductId_MachineFingerprintHash",
                table: "ClientSerialNumbers");

            migrationBuilder.DropColumn(
                name: "ExpiryDate",
                table: "IssuedLicenses");

            migrationBuilder.DropColumn(
                name: "MachineFingerprintHash",
                table: "ClientSerialNumbers");

            migrationBuilder.CreateIndex(
                name: "IX_ClientSerialNumbers_ClientId",
                table: "ClientSerialNumbers",
                column: "ClientId");
        }
    }
}
