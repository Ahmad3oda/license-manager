# Antigravity Task: Full-Stack Deployment Settings Audit and Synchronization for LicenseManager

## Objective

Audit and modify the existing `LicenseManager` solution so the deployed Angular frontend and ASP.NET Core backend are synchronized for production deployment on the server.

This is **not only a publishability task**. Antigravity must verify that both projects agree on the same deployed URLs, API paths, cookie behavior, CORS behavior, frontend reset-password links, Angular base href, publish profiles, and deployment validation endpoints.

The final result must allow:

```text
Frontend URL:
http://172.16.0.77/LicenseManager/FrontEnd/

Backend URL:
http://172.16.0.77/LicenseManager/Backend/

Backend API base:
http://172.16.0.77/LicenseManager/Backend/api

Frontend production API base used by Angular:
/LicenseManager/Backend/api
```

Use the actual deployed IIS application paths if they differ, but do not leave the solution with mismatched frontend/backend settings.

---

## Current Findings from the Uploaded Solution

### Existing projects

```text
LicenseManager.sln
LicenseManagerBackend/LicenseManager.csproj
LicenseManagerFrontend/LicenseManagerFrontend.esproj
ReqGeneratorNet/ReqGeneratorNet.csproj
```

### Backend publish profile already exists

```text
LicenseManagerBackend/Properties/PublishProfiles/FTPProfile.pubxml
```

Current backend deployment values found:

```text
SiteUrlToLaunchAfterPublish: http://172.16.0.77/LicenseManager/Backend/
FtpSitePath: /Backend
UserName: LicenseManager
```

### Frontend expected deployment values

```text
Frontend URL: http://172.16.0.77/LicenseManager/FrontEnd/
FTP path: /FrontEnd
Angular base href: /LicenseManager/FrontEnd/
```

### Existing Angular environment problem

Current file:

```text
LicenseManagerFrontend/src/environments/environment.ts
```

Current content:

```ts
export const environment = {
  production: false,
  apiUrl: '/api'
};
```

Problem:

- It is marked `production: false`.
- There is no proper production environment file.
- `/api` only works during local development if the Angular dev-server proxy is active.
- In production, the deployed frontend under `/LicenseManager/FrontEnd/` must call the backend under `/LicenseManager/Backend/api`.

### Existing Angular proxy clarification

Current file:

```text
LicenseManagerFrontend/proxy.conf.json
```

Current proxy target points to the deployed backend:

```json
{
  "/api": {
    "target": "http://172.16.0.77/LicenseManager/Backend",
    "secure": false,
    "changeOrigin": true
  }
}
```

Important:

- `proxy.conf.json` is used by `ng serve` only.
- It is **not used** after Angular is built and deployed.
- Production must not rely on Angular dev-server proxy.

### Backend `FrontendSettings` problem

Current backend file:

```text
LicenseManagerBackend/appsettings.json
```

Current value:

```json
"FrontendSettings": {
  "BaseUrl": "http://localhost:4200"
}
```

Problem:

`AuthService` uses this value to generate password reset URLs:

```csharp
var resetUrl = $"{_frontendSettings.BaseUrl.TrimEnd('/')}/reset-password?token={token}";
```

So production password reset emails will incorrectly point to `localhost:4200` unless this is fixed.

### Backend cookie problem on HTTP deployment

Current backend code in `AuthController.SetRefreshTokenCookie` uses:

```csharp
Secure = true,
SameSite = SameSiteMode.Strict
```

Problem:

The current deployment URL is HTTP:

```text
http://172.16.0.77/LicenseManager/FrontEnd/
```

A cookie with `Secure = true` is only sent over HTTPS, except special localhost behavior. Therefore refresh-token cookies may not work correctly on the deployed HTTP intranet URL.

Preferred long-term fix: enable HTTPS on the deployed server and keep `Secure = true`.

Temporary intranet HTTP fix: make cookie `Secure` configurable and set it to `false` only for the HTTP intranet deployment.

### Backend CORS status

Current backend code allows all origins:

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});
```

This works for testing, but it is too broad for production. Since frontend and backend are on the same origin (`http://172.16.0.77`) but different virtual paths, production API calls can be same-origin if Angular uses `/LicenseManager/Backend/api`. CORS is only needed for local development or true cross-origin hosting.

---

## Required Target Configuration

Antigravity must implement or verify this deployment matrix:

| Setting | Development | Production |
|---|---|---|
| Frontend URL | `http://localhost:4200/` | `http://172.16.0.77/LicenseManager/FrontEnd/` |
| Backend URL | `http://localhost:5166/` or configured launch URL | `http://172.16.0.77/LicenseManager/Backend/` |
| Angular `baseHref` | `/` | `/LicenseManager/FrontEnd/` |
| Angular `apiUrl` | `/api` with dev proxy | `/LicenseManager/Backend/api` |
| Backend `FrontendSettings:BaseUrl` | `http://localhost:4200` | `http://172.16.0.77/LicenseManager/FrontEnd` |
| Backend health URL | `http://localhost:5166/health` | `http://172.16.0.77/LicenseManager/Backend/health` |
| Refresh-token cookie Secure flag | false for HTTP localhost/intranet | false only if HTTP; true if HTTPS |

---

## Implementation Tasks

## 1. Add a production Angular environment file

Create:

```text
LicenseManagerFrontend/src/environments/environment.prod.ts
```

Use:

```ts
export const environment = {
  production: true,
  apiUrl: '/LicenseManager/Backend/api'
};
```

Reason:

Angular service classes already build all endpoints from `environment.apiUrl`, for example:

```ts
private apiUrl = environment.apiUrl + '/auth';
```

So production endpoints will become:

```text
/LicenseManager/Backend/api/auth/login
/LicenseManager/Backend/api/users
/LicenseManager/Backend/api/licenses
```

This matches backend controllers using:

```csharp
[Route("api/[controller]")]
```

## 2. Update `angular.json` production file replacement

Modify:

```text
LicenseManagerFrontend/angular.json
```

Under:

```json
projects.LicenseManagerFrontend.architect.build.configurations.production
```

Add:

```json
"fileReplacements": [
  {
    "replace": "src/environments/environment.ts",
    "with": "src/environments/environment.prod.ts"
  }
]
```

Expected production block should include both `fileReplacements` and the existing production options:

```json
"production": {
  "fileReplacements": [
    {
      "replace": "src/environments/environment.ts",
      "with": "src/environments/environment.prod.ts"
    }
  ],
  "budgets": [
    {
      "type": "initial",
      "maximumWarning": "500kB",
      "maximumError": "1MB"
    },
    {
      "type": "anyComponentStyle",
      "maximumWarning": "4kB",
      "maximumError": "8kB"
    }
  ],
  "outputHashing": "all"
}
```

## 3. Keep development `environment.ts` as dev-only

Keep:

```text
LicenseManagerFrontend/src/environments/environment.ts
```

as:

```ts
export const environment = {
  production: false,
  apiUrl: '/api'
};
```

This is acceptable only for local development using Angular dev-server proxy.

## 4. Fix local development proxy target

Modify:

```text
LicenseManagerFrontend/proxy.conf.json
```

Prefer local backend for development:

```json
{
  "/api": {
    "target": "http://localhost:5166",
    "secure": false,
    "changeOrigin": true,
    "logLevel": "debug"
  }
}
```

Reason:

The backend launch profile already uses:

```text
http://localhost:5166
```

Do not confuse the local proxy with production deployment. Production must use `environment.prod.ts`, not `proxy.conf.json`.

If the developer intentionally wants local Angular to call the deployed backend, keep a separate proxy file, for example:

```text
proxy.remote.conf.json
```

and a separate npm script:

```json
"start:remote-api": "ng serve --proxy-config proxy.remote.conf.json"
```

## 5. Update frontend build scripts

Modify:

```text
LicenseManagerFrontend/package.json
```

Add:

```json
"build:front-prod": "ng build --configuration production --base-href /LicenseManager/FrontEnd/"
```

Expected scripts section:

```json
"scripts": {
  "ng": "ng",
  "start": "ng serve",
  "build": "ng build",
  "build:front-prod": "ng build --configuration production --base-href /LicenseManager/FrontEnd/",
  "watch": "ng build --watch --configuration development",
  "test": "ng test",
  "serve:ssr:LicenseManagerFrontend": "node dist/license-manager-frontend/server/server.mjs"
}
```

## 6. Update `.esproj` build behavior

Modify:

```text
LicenseManagerFrontend/LicenseManagerFrontend.esproj
```

Change:

```xml
<ShouldRunBuildScript>false</ShouldRunBuildScript>
<BuildCommand>npm run build</BuildCommand>
```

to:

```xml
<ShouldRunBuildScript>true</ShouldRunBuildScript>
<BuildCommand>npm run build:front-prod</BuildCommand>
```

Keep/verify:

```xml
<BuildOutputFolder>$(MSBuildProjectDirectory)\dist\license-manager-frontend\browser</BuildOutputFolder>
```

Also exclude generated and dependency folders:

```xml
<DefaultItemExcludes>$(DefaultItemExcludes);dist/**;node_modules/**</DefaultItemExcludes>
```

## 7. If using the frontend static host wrapper, make it validate API settings before publish

If the previous task created:

```text
LicenseManagerFrontendHost/LicenseManagerFrontendHost.csproj
```

then update its publish target so it verifies the Angular production output after build.

After `npm run build:front-prod`, check:

```text
LicenseManagerFrontend/dist/license-manager-frontend/browser/index.html
```

It must contain:

```html
<base href="/LicenseManager/FrontEnd/">
```

Also check bundled output does **not** contain these wrong values:

```text
localhost:4200
/api/auth
```

Note: because Angular bundles are hashed/minified, a simple text search may not always be perfect, but Antigravity should still add a best-effort validation script.

## 8. Add backend production settings

Create:

```text
LicenseManagerBackend/appsettings.Production.json
```

Use this structure, but do not hard-code secrets:

```json
{
  "FrontendSettings": {
    "BaseUrl": "http://172.16.0.77/LicenseManager/FrontEnd"
  },
  "Cors": {
    "AllowedOrigins": [
      "http://172.16.0.77",
      "http://localhost:4200"
    ]
  },
  "AuthCookie": {
    "Secure": false,
    "SameSite": "Strict"
  }
}
```

Important:

- `AuthCookie:Secure` must be `false` only because the current deployed URL is HTTP.
- When HTTPS is enabled, change it to `true`.
- Do not put database passwords, mail app passwords, JWT secrets, RSA private keys, or FTP passwords in committed production files.

## 9. Move sensitive backend values out of committed `appsettings.json`

The current backend `appsettings.json` contains sensitive values, including connection string credentials, JWT secret, mail credentials, and crypto keys.

Antigravity must not print or duplicate those values. It must refactor configuration so secrets are loaded from one of these safer places:

1. IIS environment variables through `web.config` or server configuration.
2. Machine-level/user-level environment variables.
3. A server-only `appsettings.Production.local.json` file that is excluded from source control.
4. User Secrets for local development only.

Minimum required change:

Add to `.gitignore`:

```gitignore
**/appsettings.Production.local.json
*.pubxml.user
**/node_modules/
**/dist/
**/bin/
**/obj/
.vs/
```

Optional but preferred:

Load a local override file in `Program.cs`:

```csharp
builder.Configuration.AddJsonFile("appsettings.Production.local.json", optional: true, reloadOnChange: false);
```

Only use this for non-committed server-local secrets.

## 10. Make refresh-token cookie behavior configurable

Modify `AuthController.SetRefreshTokenCookie` so it does not hard-code `Secure = true` for an HTTP deployment.

Create a model:

```text
LicenseManagerBackend/Application/Models/AuthCookieSettings.cs
```

```csharp
namespace LicenseManagerBackend.Application.Models
{
    public class AuthCookieSettings
    {
        public bool Secure { get; set; } = true;
        public string SameSite { get; set; } = "Strict";
    }
}
```

Register it in `Program.cs`:

```csharp
builder.Services.Configure<AuthCookieSettings>(builder.Configuration.GetSection("AuthCookie"));
```

Inject it into `AuthController`:

```csharp
private readonly AuthCookieSettings _authCookieSettings;

public AuthController(IAuthService authService, IOptions<AuthCookieSettings> authCookieSettings)
{
    _authService = authService;
    _authCookieSettings = authCookieSettings.Value;
}
```

Then update cookie creation:

```csharp
private void SetRefreshTokenCookie(string token)
{
    var sameSite = _authCookieSettings.SameSite?.Equals("None", StringComparison.OrdinalIgnoreCase) == true
        ? SameSiteMode.None
        : _authCookieSettings.SameSite?.Equals("Lax", StringComparison.OrdinalIgnoreCase) == true
            ? SameSiteMode.Lax
            : SameSiteMode.Strict;

    var cookieOptions = new CookieOptions
    {
        HttpOnly = true,
        Secure = _authCookieSettings.Secure,
        SameSite = sameSite,
        Expires = DateTime.UtcNow.AddDays(30),
        Path = "/LicenseManager/Backend"
    };

    Response.Cookies.Append("refreshToken", token, cookieOptions);
}
```

For the current same-origin virtual-path deployment:

```json
"AuthCookie": {
  "Secure": false,
  "SameSite": "Strict"
}
```

For future HTTPS production:

```json
"AuthCookie": {
  "Secure": true,
  "SameSite": "Strict"
}
```

If frontend and backend become truly cross-origin later, revisit this. Cross-origin cookie auth usually requires `SameSite=None`, `Secure=true`, HTTPS, and CORS credentials.

## 11. Replace broad CORS with configured CORS

Modify `Program.cs`.

Replace current `AllowAll` policy with a configured policy:

```csharp
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        }
        else
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
    });
});
```

Then replace:

```csharp
app.UseCors("AllowAll");
```

with:

```csharp
app.UseCors("FrontendCors");
```

Note:

If the frontend calls the backend using `/LicenseManager/Backend/api`, production is same-origin and CORS is not the main dependency. CORS still helps for local Angular development from `http://localhost:4200`.

## 12. Add backend health and deployment verification endpoints

Modify `Program.cs`.

Add service:

```csharp
builder.Services.AddHealthChecks();
```

Add endpoints before `app.Run()`:

```csharp
app.MapHealthChecks("/health");

app.MapGet("/api/ping", (IConfiguration config, IWebHostEnvironment env) => Results.Ok(new
{
    service = "LicenseManagerBackend",
    status = "Running",
    environment = env.EnvironmentName,
    machine = Environment.MachineName,
    frontendBaseUrl = config["FrontendSettings:BaseUrl"],
    utc = DateTime.UtcNow
}));
```

Do not return secrets, connection strings, JWT keys, mail passwords, or crypto keys.

Expected production tests:

```text
http://172.16.0.77/LicenseManager/Backend/health
http://172.16.0.77/LicenseManager/Backend/api/ping
```

## 13. Validate backend publish profile hygiene

Current backend publish profile folder includes:

```text
LicenseManagerBackend/Properties/PublishProfiles/FTPProfile.pubxml.user
```

Antigravity must ensure `.pubxml.user` files are not committed.

Update `.gitignore`:

```gitignore
*.pubxml.user
```

In the backend `.pubxml`, change:

```xml
<_SavePWD>true</_SavePWD>
```

to:

```xml
<_SavePWD>false</_SavePWD>
```

Do not commit FTP passwords.

Recommended backend publish profile values:

```xml
<SiteUrlToLaunchAfterPublish>http://172.16.0.77/LicenseManager/Backend/</SiteUrlToLaunchAfterPublish>
<FtpSitePath>/Backend</FtpSitePath>
<UserName>LicenseManager</UserName>
<_SavePWD>false</_SavePWD>
```

Recommended frontend publish profile values if `LicenseManagerFrontendHost` exists:

```xml
<SiteUrlToLaunchAfterPublish>http://172.16.0.77/LicenseManager/FrontEnd/</SiteUrlToLaunchAfterPublish>
<FtpSitePath>/FrontEnd</FtpSitePath>
<UserName>LicenseManager</UserName>
<_SavePWD>false</_SavePWD>
```

## 14. Add a deployment validation script

Create:

```text
deployment/Validate-LicenseManagerDeployment.ps1
```

Use:

```powershell
param(
    [string]$BaseUrl = "http://172.16.0.77",
    [string]$FrontendPath = "/LicenseManager/FrontEnd/",
    [string]$BackendPath = "/LicenseManager/Backend/"
)

$ErrorActionPreference = "Stop"

$frontendUrl = "$BaseUrl$FrontendPath"
$healthUrl = "$BaseUrl$BackendPath".TrimEnd('/') + "/health"
$pingUrl = "$BaseUrl$BackendPath".TrimEnd('/') + "/api/ping"

Write-Host "Checking frontend: $frontendUrl"
$frontend = Invoke-WebRequest -Uri $frontendUrl -UseBasicParsing
if ($frontend.StatusCode -ne 200) { throw "Frontend did not return 200." }
if ($frontend.Content -notmatch '<base href="/LicenseManager/FrontEnd/">') {
    throw "Frontend index.html does not contain the expected base href."
}

Write-Host "Checking backend health: $healthUrl"
$health = Invoke-WebRequest -Uri $healthUrl -UseBasicParsing
if ($health.StatusCode -ne 200) { throw "Backend health did not return 200." }

Write-Host "Checking backend ping: $pingUrl"
$ping = Invoke-RestMethod -Uri $pingUrl
if ($ping.service -ne "LicenseManagerBackend") { throw "Backend ping response is not from LicenseManagerBackend." }
if ($ping.frontendBaseUrl -notmatch "/LicenseManager/FrontEnd") {
    throw "Backend FrontendSettings:BaseUrl is not set to the deployed frontend URL."
}

Write-Host "Deployment validation passed."
Write-Host "Frontend: $frontendUrl"
Write-Host "Backend health: $healthUrl"
Write-Host "Backend ping machine: $($ping.machine)"
```

## 15. Add a source-level validation script

Create:

```text
deployment/Validate-LicenseManagerSourceSettings.ps1
```

Use this to catch mismatches before deployment:

```powershell
$ErrorActionPreference = "Stop"

$frontendEnvProd = "LicenseManagerFrontend/src/environments/environment.prod.ts"
$angularJson = "LicenseManagerFrontend/angular.json"
$packageJson = "LicenseManagerFrontend/package.json"
$backendProd = "LicenseManagerBackend/appsettings.Production.json"
$backendProgram = "LicenseManagerBackend/Program.cs"

if (!(Test-Path $frontendEnvProd)) { throw "Missing environment.prod.ts" }
if ((Get-Content $frontendEnvProd -Raw) -notmatch "/LicenseManager/Backend/api") {
    throw "environment.prod.ts does not point to /LicenseManager/Backend/api"
}

if ((Get-Content $angularJson -Raw) -notmatch "fileReplacements") {
    throw "angular.json production configuration does not define fileReplacements"
}

if ((Get-Content $packageJson -Raw) -notmatch "--base-href /LicenseManager/FrontEnd/") {
    throw "package.json build:front-prod does not use the correct base href"
}

if (!(Test-Path $backendProd)) { throw "Missing appsettings.Production.json" }
if ((Get-Content $backendProd -Raw) -notmatch "LicenseManager/FrontEnd") {
    throw "appsettings.Production.json does not set FrontendSettings:BaseUrl to the deployed frontend URL"
}

if ((Get-Content $backendProgram -Raw) -notmatch "MapHealthChecks") {
    throw "Program.cs does not map health checks"
}

Write-Host "Source settings validation passed."
```

## 16. Update README deployment section

Create or update:

```text
README.Deployment.md
```

It must document:

```text
Backend publish target: /Backend
Backend URL: http://172.16.0.77/LicenseManager/Backend/
Frontend publish target: /FrontEnd
Frontend URL: http://172.16.0.77/LicenseManager/FrontEnd/
Frontend API base: /LicenseManager/Backend/api
Frontend Angular base href: /LicenseManager/FrontEnd/
Backend FrontendSettings:BaseUrl: http://172.16.0.77/LicenseManager/FrontEnd
```

Also document the validation commands:

```powershell
powershell -ExecutionPolicy Bypass -File deployment/Validate-LicenseManagerSourceSettings.ps1
powershell -ExecutionPolicy Bypass -File deployment/Validate-LicenseManagerDeployment.ps1
```

---

## Required Acceptance Criteria

The task is complete only when all of the following are true:

1. Angular has a real production environment file.
2. Angular production build uses `environment.prod.ts` through `fileReplacements`.
3. Angular production `apiUrl` is `/LicenseManager/Backend/api` unless Antigravity verifies a different real backend IIS path.
4. Angular production build uses `--base-href /LicenseManager/FrontEnd/`.
5. Published frontend `index.html` contains `<base href="/LicenseManager/FrontEnd/">`.
6. Backend `FrontendSettings:BaseUrl` is production-ready and no longer points to `localhost:4200` in production.
7. Password reset email links point to the deployed frontend URL.
8. Backend exposes `/health` and `/api/ping`.
9. `/api/ping` returns machine/environment/frontendBaseUrl but no secrets.
10. Backend cookie `Secure` behavior is configurable, and the HTTP intranet deployment does not break refresh-token cookies.
11. CORS is configured from settings instead of hard-coded `AllowAll`, unless Antigravity documents why same-origin production does not need CORS.
12. `.pubxml.user` files are ignored and not committed.
13. FTP password is not committed.
14. `deployment/Validate-LicenseManagerSourceSettings.ps1` passes.
15. `deployment/Validate-LicenseManagerDeployment.ps1` passes against `http://172.16.0.77` after publishing.
16. Frontend browser DevTools Network tab shows API calls going to `/LicenseManager/Backend/api/...`, not `localhost` and not plain `/api/...` unless a reverse proxy is explicitly configured.
17. Login, refresh-token flow, logout, and forgot-password/reset-password work on the deployed server.

---

## Do Not Do These Things

- Do not hard-code FTP passwords.
- Do not commit `.pubxml.user`.
- Do not commit database passwords, mail app passwords, JWT secrets, RSA private keys, or machine-specific production secrets.
- Do not rely on `proxy.conf.json` for production.
- Do not leave backend `FrontendSettings:BaseUrl` pointing to `localhost:4200`.
- Do not leave Angular production API calls pointing to `localhost`.
- Do not leave Angular production API calls pointing to `/api` unless the server has an explicitly configured reverse proxy from `/api` to `/LicenseManager/Backend/api`.
- Do not keep `Secure = true` for auth cookies on an HTTP-only deployment.
- Do not weaken cookie security permanently; switch back to HTTPS and `Secure = true` when HTTPS is available.

---

## Official References for Antigravity

- Angular deployment guide: https://angular.dev/tools/cli/deployment
- Angular build environments and file replacements: https://angular.dev/tools/cli/environments
- Angular workspace configuration: https://angular.dev/reference/configs/workspace-config
- Visual Studio JavaScript `.esproj` project settings: https://learn.microsoft.com/en-us/visualstudio/javascript/property-pages-javascript-esproj?view=visualstudio
- Visual Studio JavaScript Project System MSBuild reference: https://learn.microsoft.com/en-us/visualstudio/javascript/javascript-project-system-msbuild-reference?view=visualstudio
- ASP.NET Core configuration: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-10.0
- ASP.NET Core health checks: https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0
- ASP.NET Core SameSite cookies: https://learn.microsoft.com/en-us/aspnet/core/security/samesite?view=aspnetcore-10.0
- MDN Secure cookie behavior: https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Set-Cookie
