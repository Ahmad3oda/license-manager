using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddExpiredStatusToLicense : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_IssuedLicense_Status",
                table: "IssuedLicenses");

            migrationBuilder.AddCheckConstraint(
                name: "CK_IssuedLicense_Status",
                table: "IssuedLicenses",
                sql: "[Status] IN ('Pending', 'Running', 'Revoked', 'Expired')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_IssuedLicense_Status",
                table: "IssuedLicenses");

            migrationBuilder.AddCheckConstraint(
                name: "CK_IssuedLicense_Status",
                table: "IssuedLicenses",
                sql: "[Status] IN ('Pending', 'Running', 'Revoked')");
        }
    }
}
