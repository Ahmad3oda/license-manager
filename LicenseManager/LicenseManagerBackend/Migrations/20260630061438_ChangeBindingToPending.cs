using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Migrations
{
    /// <inheritdoc />
    public partial class ChangeBindingToPending : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LicenseRequest_RequestStatus",
                table: "LicenseRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_IssuedLicense_Status",
                table: "IssuedLicenses");

            migrationBuilder.Sql("UPDATE LicenseRequests SET RequestStatus = 'Pending' WHERE RequestStatus = 'Binding'");
            migrationBuilder.Sql("UPDATE IssuedLicenses SET Status = 'Pending' WHERE Status = 'Binding'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LicenseRequest_RequestStatus",
                table: "LicenseRequests",
                sql: "[RequestStatus] IN ('Pending', 'Approved', 'Rejected')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_IssuedLicense_Status",
                table: "IssuedLicenses",
                sql: "[Status] IN ('Pending', 'Running', 'Revoked')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LicenseRequest_RequestStatus",
                table: "LicenseRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_IssuedLicense_Status",
                table: "IssuedLicenses");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LicenseRequest_RequestStatus",
                table: "LicenseRequests",
                sql: "[RequestStatus] IN ('Binding', 'Approved', 'Rejected')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_IssuedLicense_Status",
                table: "IssuedLicenses",
                sql: "[Status] IN ('Binding', 'Running', 'Revoked')");
        }
    }
}
