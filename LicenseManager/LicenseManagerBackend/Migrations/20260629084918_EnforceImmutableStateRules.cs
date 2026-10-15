using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LicenseManager.Migrations
{
    /// <inheritdoc />
    public partial class EnforceImmutableStateRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [LicenseRequests] SET [RequestStatus] = 'Binding' WHERE [RequestStatus] NOT IN ('Binding', 'Approved', 'Rejected')");
            migrationBuilder.Sql("UPDATE [LicenseRequests] SET [RequestType] = 'Activate' WHERE [RequestType] NOT IN ('Activate', 'Renew')");
            migrationBuilder.Sql("UPDATE [IssuedLicenses] SET [Status] = 'Binding' WHERE [Status] NOT IN ('Binding', 'Running', 'Revoked')");

            migrationBuilder.AlterColumn<string>(
                name: "RequestStatus",
                table: "LicenseRequests",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LicenseRequest_RequestSource",
                table: "LicenseRequests",
                sql: "[RequestSource] IN ('API', 'Uploaded')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LicenseRequest_RequestStatus",
                table: "LicenseRequests",
                sql: "[RequestStatus] IN ('Binding', 'Approved', 'Rejected')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LicenseRequest_RequestType",
                table: "LicenseRequests",
                sql: "[RequestType] IN ('Activate', 'Renew')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_IssuedLicense_Status",
                table: "IssuedLicenses",
                sql: "[Status] IN ('Binding', 'Running', 'Revoked')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LicenseRequest_RequestSource",
                table: "LicenseRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LicenseRequest_RequestStatus",
                table: "LicenseRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LicenseRequest_RequestType",
                table: "LicenseRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_IssuedLicense_Status",
                table: "IssuedLicenses");

            migrationBuilder.AlterColumn<string>(
                name: "RequestStatus",
                table: "LicenseRequests",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);
        }
    }
}
