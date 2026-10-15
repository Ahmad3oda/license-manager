# Controller Endpoints and Permissions

## AuthController.cs
- [HttpPost("login")] **Login** => $HasPermission([AllowAnonymous])`n- [HttpPost("refresh")] **Refresh** => $HasPermission()`n- [HttpPost("logout")] **Logout** => $HasPermission()`n- [HttpPost("forgot-password")] **ForgotPassword** => $HasPermission()`n- [HttpPost("validate-reset-token")] **ValidateResetToken** => $HasPermission()`n- [HttpPost("reset-password")] **ResetPassword** => $HasPermission()`n
## ClientsController.cs
- [HttpGet("paged")] **GetPaged** => $HasPermission(Clients.View)`n- [HttpGet] **GetAll** => $HasPermission(Clients.View)`n- [HttpGet("{id}")] **GetById** => $HasPermission(Clients.View)`n- [HttpPost] **Create** => $HasPermission(Clients.Create)`n- [HttpPut("{id}")] **Update** => $HasPermission(Clients.Edit)`n- [HttpDelete("{id}")] **Delete** => $HasPermission(Clients.Delete)`n- [HttpPut("{id}/reactivate")] **Reactivate** => $HasPermission(Clients.Reactivate)`n- [HttpGet("stats")] **GetStats** => $HasPermission(Clients.View)`n
## ClientSerialNumbersController.cs
- [HttpGet("paged")] **GetPaged** => $HasPermission(SerialNumbers.View)`n- [HttpGet] **GetAll** => $HasPermission(SerialNumbers.View)`n- [HttpGet("{id}")] **GetById** => $HasPermission(SerialNumbers.View)`n- [HttpGet("{id}/events")] **GetEvents** => $HasPermission(SerialNumbers.ViewEvents)`n- [HttpGet("stats")] **GetStats** => $HasPermission(SerialNumbers.View)`n
## ContractTemplatesController.cs
- [HttpGet("paged")] **GetPaged** => $HasPermission(ContractTemplates.View)`n
## DashboardController.cs
- [HttpGet("stats")] **GetStats** => $HasPermission(Dashboard.View)`n
## LicenseRequestsController.cs
- [HttpGet("paged")] **GetPaged** => $HasPermission(LicenseRequests.View)`n- [HttpGet] **GetAll** => $HasPermission(LicenseRequests.View)`n- [HttpGet("{id}")] **GetById** => $HasPermission(LicenseRequests.View)`n- [HttpGet("{id}/renewal-context")] **GetRenewalContext** => $HasPermission(LicenseRequests.View)`n- [HttpPost("register")] **Register** => $HasPermission([AllowAnonymous])`n- [HttpPost("{id}/approve")] **Approve** => $HasPermission(LicenseRequests.Approve)`n- [HttpPost("{id}/reject")] **Reject** => $HasPermission(LicenseRequests.Reject)`n- [HttpGet("stats")] **GetStats** => $HasPermission(LicenseRequests.View)`n- [HttpGet("pending-count")] **GetPendingCount** => $HasPermission(LicenseRequests.View)`n- [HttpGet("{id}/events")] **GetEvents** => $HasPermission(LicenseRequests.ViewEvents)`n
## LicensesController.cs
- [HttpGet("paged")] **GetPaged** => $HasPermission(Licenses.View)`n- [HttpPost("bind")] **BindLicense** => $HasPermission([AllowAnonymous])`n- [HttpGet("{id}/events")] **GetEvents** => $HasPermission(Licenses.ViewEvents)`n- [HttpPut("{id}/status")] **ChangeStatus** => $HasPermission(Licenses.ChangeStatus)`n- [HttpGet("{id}/contract")] **GetContract** => $HasPermission(Contracts.View)`n- [HttpPut("{id}/contract")] **UpdateContract** => $HasPermission(Licenses.EditContract)`n- [HttpGet("stats")] **GetStats** => $HasPermission(Licenses.View)`n- [HttpGet("{id}/download")] **DownloadLicense** => $HasPermission(Licenses.Download)`n
## MailController.cs
- [HttpGet("smtp")] **GetSmtpSettings** => $HasPermission(SMTPSettings.View)`n- [HttpPut("smtp")] **UpdateSmtpSettings** => $HasPermission(SMTPSettings.Edit)`n- [HttpPost("test")] **TestConnection** => $HasPermission(SMTPSettings.TestEmail)`n
## PermissionsController.cs
- [HttpGet] **GetAllPermissions** => $HasPermission(Permissions.View)`n
## ProductsController.cs
- [HttpGet("paged")] **GetPaged** => $HasPermission(Products.View)`n- [HttpGet] **GetAll** => $HasPermission(Products.View)`n- [HttpGet("{id}")] **GetById** => $HasPermission(Products.View)`n- [HttpPost] **Create** => $HasPermission(Products.Create)`n- [HttpPut("{id}")] **Update** => $HasPermission(Products.Edit)`n- [HttpGet("stats")] **GetStats** => $HasPermission(Products.View)`n
## RolesController.cs
- [HttpPost] **CreateRole** => $HasPermission(Roles.Create)`n- [HttpGet("{code}")] **GetRole** => $HasPermission(Roles.View)`n- [HttpGet] **GetAllRoles** => $HasPermission(Roles.View)`n- [HttpGet("paged")] **GetPaged** => $HasPermission(Roles.View)`n- [HttpPut("{code}")] **UpdateRole** => $HasPermission(Roles.Edit)`n
## UsersController.cs
- [HttpPost] **CreateUser** => $HasPermission(Users.Create)`n- [HttpGet("{id}")] **GetUser** => $HasPermission(Users.View)`n- [HttpGet("stats")] **GetStats** => $HasPermission(Users.View)`n- [HttpGet] **GetAllUsers** => $HasPermission(Users.View)`n- [HttpGet("paged")] **GetPaged** => $HasPermission(Users.View)`n- [HttpPut("{id}")] **UpdateUser** => $HasPermission(Users.Edit)`n- [HttpDelete("{id}")] **DeleteUser** => $HasPermission(Users.Delete)`n

