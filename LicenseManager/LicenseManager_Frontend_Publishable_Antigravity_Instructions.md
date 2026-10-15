# Antigravity Task: Make the LicenseManager Angular Frontend Publishable from Visual Studio 2022

## Objective

Modify the existing `LicenseManager` solution so the Angular frontend can be published from Visual Studio 2022 using the normal **Publish** workflow, including FTP/FTPS deployment.

The existing frontend project is an Angular/JavaScript project:

```text
LicenseManagerFrontend/LicenseManagerFrontend.esproj
```

Do **not** try to force the `.esproj` project itself to become an ASP.NET publishable project. Instead, add a small ASP.NET Core static-host wrapper project that is publishable by Visual Studio and that automatically builds/copies the Angular production output during publish.

The final result should allow this flow:

```text
Right-click LicenseManagerFrontendHost
→ Publish
→ FTP/FTPS Server
→ Publish to /FrontEnd
→ Browse http://172.16.0.77/LicenseManager/FrontEnd/
```

## Current Facts from the Solution

Existing solution:

```text
LicenseManager.sln
```

Existing backend:

```text
LicenseManagerBackend/LicenseManager.csproj
```

Existing frontend:

```text
LicenseManagerFrontend/LicenseManagerFrontend.esproj
```

Existing Angular output path:

```text
LicenseManagerFrontend/dist/license-manager-frontend/browser/
```

Target frontend URL:

```text
http://172.16.0.77/LicenseManager/FrontEnd/
```

Required Angular base href:

```text
/LicenseManager/FrontEnd/
```

Required FTP target path:

```text
/FrontEnd
```

FTP server:

```text
172.16.0.77
```

FTP user:

```text
LicenseManager
```

Do **not** hard-code or commit the FTP password. Let Visual Studio store the password in the user-specific `.pubxml.user` file, or require manual entry during publish.

## Why This Change Is Needed

Visual Studio JavaScript/Angular projects use the `.esproj` format. They can be built and configured through JavaScript Project System MSBuild properties such as `ShouldRunBuildScript`, `BuildCommand`, and `BuildOutputFolder`, but they are not equivalent to ASP.NET Core web projects for the classic Visual Studio FTP publish workflow.

Official references:

- Visual Studio JavaScript Project System `.esproj` property pages: https://learn.microsoft.com/en-us/visualstudio/javascript/property-pages-javascript-esproj?view=visualstudio
- JavaScript Project System MSBuild properties: https://learn.microsoft.com/en-us/visualstudio/javascript/javascript-project-system-msbuild-reference?view=visualstudio
- Visual Studio publish profiles for ASP.NET Core: https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/visual-studio-publish-profiles?view=aspnetcore-10.0
- Angular deployment guide: https://angular.dev/tools/cli/deployment

Angular routed apps also need a server fallback to `index.html` for deep links and browser refreshes. The ASP.NET Core wrapper should handle this with `MapFallbackToFile("index.html")`.

## Implementation Plan

### Step 1 — Update `LicenseManagerFrontend/package.json`

Add a production build script that uses the correct deployment base href.

Current file:

```text
LicenseManagerFrontend/package.json
```

Add this script:

```json
"build:front-prod": "ng build --configuration production --base-href /LicenseManager/FrontEnd/"
```

Expected `scripts` section:

```json
{
  "scripts": {
    "ng": "ng",
    "start": "ng serve",
    "build": "ng build",
    "build:front-prod": "ng build --configuration production --base-href /LicenseManager/FrontEnd/",
    "watch": "ng build --watch --configuration development",
    "test": "ng test",
    "serve:ssr:LicenseManagerFrontend": "node dist/license-manager-frontend/server/server.mjs"
  }
}
```

Do not remove the existing scripts unless they are proven unused.

### Step 2 — Update `LicenseManagerFrontend/LicenseManagerFrontend.esproj`

Update the `.esproj` so Visual Studio builds the frontend consistently when requested.

Current file:

```text
LicenseManagerFrontend/LicenseManagerFrontend.esproj
```

Replace it with:

```xml
<Project Sdk="Microsoft.VisualStudio.JavaScript.Sdk/1.0.784122">
  <PropertyGroup>
    <StartupCommand>npm run start</StartupCommand>
    <JavaScriptTestRoot>src\</JavaScriptTestRoot>
    <JavaScriptTestFramework>Jasmine</JavaScriptTestFramework>
    <ShouldRunBuildScript>true</ShouldRunBuildScript>
    <BuildCommand>npm run build:front-prod</BuildCommand>
    <BuildOutputFolder>$(MSBuildProjectDirectory)\dist\license-manager-frontend\browser</BuildOutputFolder>
    <DefaultItemExcludes>$(DefaultItemExcludes);dist/**;node_modules/**</DefaultItemExcludes>
  </PropertyGroup>
</Project>
```

Notes:

- `ShouldRunBuildScript` must be `true`.
- `BuildCommand` must use the production script with the correct base href.
- Exclude `dist` and `node_modules` from normal project item discovery.

### Step 3 — Add a new publishable ASP.NET Core static host project

Create a new folder:

```text
LicenseManagerFrontendHost/
```

Create this project file:

```text
LicenseManagerFrontendHost/LicenseManagerFrontendHost.csproj
```

Use this content:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPublishable>true</IsPublishable>
    <SpaRoot>..\LicenseManagerFrontend\</SpaRoot>
    <SpaOutputRoot>$(SpaRoot)dist\license-manager-frontend\browser\</SpaOutputRoot>
  </PropertyGroup>

  <Target Name="BuildAngularForPublish" BeforeTargets="ComputeFilesToPublish">
    <Message Importance="high" Text="Building Angular frontend for production publish..." />
    <Exec WorkingDirectory="$(SpaRoot)" Command="npm ci" Condition="!Exists('$(SpaRoot)node_modules')" />
    <Exec WorkingDirectory="$(SpaRoot)" Command="npm run build:front-prod" />

    <RemoveDir Directories="$(MSBuildProjectDirectory)\wwwroot" />
    <MakeDir Directories="$(MSBuildProjectDirectory)\wwwroot" />

    <ItemGroup>
      <AngularDistFiles Include="$(SpaOutputRoot)**\*" />
    </ItemGroup>

    <Copy
      SourceFiles="@(AngularDistFiles)"
      DestinationFiles="@(AngularDistFiles->'$(MSBuildProjectDirectory)\wwwroot\%(RecursiveDir)%(Filename)%(Extension)')"
      SkipUnchangedFiles="false" />

    <ItemGroup>
      <FrontendFilesToPublish Include="wwwroot\**\*" />
      <ResolvedFileToPublish Include="@(FrontendFilesToPublish->'%(FullPath)')" Exclude="@(ResolvedFileToPublish)">
        <RelativePath>%(FrontendFilesToPublish.Identity)</RelativePath>
        <CopyToPublishDirectory>PreserveNewest</CopyToPublishDirectory>
      </ResolvedFileToPublish>
    </ItemGroup>
  </Target>
</Project>
```

Purpose:

- The project is a real ASP.NET Core Web SDK project, so Visual Studio will show the Publish option.
- Before publish, it runs the Angular production build.
- It copies Angular output from:

```text
LicenseManagerFrontend/dist/license-manager-frontend/browser/
```

into:

```text
LicenseManagerFrontendHost/wwwroot/
```

- It includes the copied files in the publish output.

### Step 4 — Add `Program.cs` for static hosting and Angular route fallback

Create:

```text
LicenseManagerFrontendHost/Program.cs
```

Use:

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// Angular SPA fallback for deep links and browser refreshes.
app.MapFallbackToFile("index.html");

app.Run();
```

This removes the need for IIS URL Rewrite for Angular routes because ASP.NET Core handles the fallback internally.

### Step 5 — Add optional `appsettings.json`

Create:

```text
LicenseManagerFrontendHost/appsettings.json
```

Use an empty object for now:

```json
{}
```

Do not configure secrets here.

### Step 6 — Add `web.config` only if required

Normally Visual Studio will generate the required ASP.NET Core IIS `web.config` during publish.

Do not add a static Angular rewrite `web.config` to this wrapper project unless testing proves the generated ASP.NET Core `web.config` is not enough.

Reason: this wrapper project is an ASP.NET Core app, not a pure static IIS folder. Angular fallback is handled by this line in `Program.cs`:

```csharp
app.MapFallbackToFile("index.html");
```

### Step 7 — Add the new project to the solution

Run from the solution root:

```powershell
dotnet sln LicenseManager.sln add LicenseManagerFrontendHost\LicenseManagerFrontendHost.csproj
```

Or add it through Visual Studio:

```text
Solution Explorer
→ Right-click Solution
→ Add
→ Existing Project
→ LicenseManagerFrontendHost/LicenseManagerFrontendHost.csproj
```

### Step 8 — Add project build dependency if needed

The wrapper project already invokes `npm run build:front-prod` directly, so a formal project reference to the `.esproj` is optional.

If adding a project reference, use:

```xml
<ItemGroup>
  <ProjectReference Include="..\LicenseManagerFrontend\LicenseManagerFrontend.esproj" ReferenceOutputAssembly="false" />
</ItemGroup>
```

However, this is not required because the wrapper project's publish target already builds the Angular project through NPM.

### Step 9 — Create a Visual Studio publish profile

After adding the new project, Visual Studio should show **Publish** when right-clicking:

```text
LicenseManagerFrontendHost
```

Create the profile through Visual Studio UI rather than manually committing credentials.

Use:

```text
Target: FTP/FTPS Server
Server: ftp://172.16.0.77
Site path: /FrontEnd
User name: LicenseManager
Destination URL: http://172.16.0.77/LicenseManager/FrontEnd/
Passive mode: enabled
Save password: optional for the local developer only; do not commit it
```

If creating a `.pubxml` template, place it here:

```text
LicenseManagerFrontendHost/Properties/PublishProfiles/FrontEnd-FTP.pubxml
```

Use this template without password:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Project>
  <PropertyGroup>
    <WebPublishMethod>FTP</WebPublishMethod>
    <LaunchSiteAfterPublish>true</LaunchSiteAfterPublish>
    <LastUsedBuildConfiguration>Release</LastUsedBuildConfiguration>
    <LastUsedPlatform>Any CPU</LastUsedPlatform>
    <SiteUrlToLaunchAfterPublish>http://172.16.0.77/LicenseManager/FrontEnd/</SiteUrlToLaunchAfterPublish>
    <publishUrl>ftp://172.16.0.77/FrontEnd</publishUrl>
    <FtpSitePath>/FrontEnd</FtpSitePath>
    <UserName>LicenseManager</UserName>
    <FtpPassiveMode>true</FtpPassiveMode>
    <DeleteExistingFiles>true</DeleteExistingFiles>
    <_SavePWD>false</_SavePWD>
    <TargetFramework>net9.0</TargetFramework>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <SelfContained>false</SelfContained>
  </PropertyGroup>
</Project>
```

Do not commit `.pubxml.user` files.

Add or verify `.gitignore` contains:

```gitignore
*.pubxml.user
**/node_modules/
**/dist/
**/bin/
**/obj/
.vs/
```

### Step 10 — Validate Angular base href after publish build

After building/publishing, inspect:

```text
LicenseManagerFrontendHost/wwwroot/index.html
```

It must contain:

```html
<base href="/LicenseManager/FrontEnd/">
```

If it still contains:

```html
<base href="/">
```

then the Angular production build script was not used correctly.

### Step 11 — Validate API base URL

Current Angular environment file has:

```ts
export const environment = {
  production: false,
  apiUrl: '/api'
};
```

Antigravity should verify where the backend API is actually hosted.

If backend API is available at:

```text
http://172.16.0.77/api
```

then `/api` is acceptable.

If backend API is available under:

```text
http://172.16.0.77/LicenseManager/api
```

then production API configuration must be changed accordingly.

Recommended improvement: add a production environment file or runtime configuration so the API URL is not hard-coded incorrectly.

Possible production environment file:

```text
LicenseManagerFrontend/src/environments/environment.prod.ts
```

Example:

```ts
export const environment = {
  production: true,
  apiUrl: '/LicenseManager/api'
};
```

Then update `angular.json` production configuration with file replacement if the codebase uses Angular environments.

### Step 12 — Test locally before FTP publish

From the solution root:

```powershell
dotnet build LicenseManagerFrontendHost\LicenseManagerFrontendHost.csproj -c Release
```

Then run:

```powershell
dotnet run --project LicenseManagerFrontendHost\LicenseManagerFrontendHost.csproj -c Release
```

Open the local URL shown by ASP.NET Core and verify:

- `index.html` loads.
- Main JavaScript and CSS files load.
- Angular routes work.
- Refreshing an Angular route does not produce 404.

### Step 13 — Test Visual Studio publish

In Visual Studio 2022:

```text
Right-click LicenseManagerFrontendHost
→ Publish
→ Use the FrontEnd FTP profile
→ Publish
```

Then browse:

```text
http://172.16.0.77/LicenseManager/FrontEnd/
```

Also test a deep route, for example:

```text
http://172.16.0.77/LicenseManager/FrontEnd/dashboard
```

Refresh the page. It should still load the Angular app instead of returning 404.

## Acceptance Criteria

The task is complete only when all the following are true:

1. `LicenseManagerFrontendHost` exists and is included in `LicenseManager.sln`.
2. Right-clicking `LicenseManagerFrontendHost` in Visual Studio 2022 shows **Publish**.
3. Publishing `LicenseManagerFrontendHost` runs the Angular production build automatically.
4. Published `index.html` contains:

```html
<base href="/LicenseManager/FrontEnd/">
```

5. The publish output contains only the host app and compiled Angular assets, not Angular source files and not `node_modules`.
6. The frontend opens at:

```text
http://172.16.0.77/LicenseManager/FrontEnd/
```

7. Angular deep links work after refresh.
8. FTP password is not committed to source control.
9. `.pubxml.user`, `node_modules`, `dist`, `bin`, `obj`, and `.vs` are ignored by source control.

## Important Deployment Warning

If the IIS server folder `/FrontEnd` is configured only as a static folder and **not** as an ASP.NET Core application, this ASP.NET Core wrapper may not run correctly. In that case, either:

1. Convert `/LicenseManager/FrontEnd` into an IIS Application, then publish this wrapper project there, or
2. Use the static-only deployment approach: publish Angular `dist/license-manager-frontend/browser/` contents directly and use an IIS URL Rewrite `web.config`.

The preferred target for this task is option 1: make `/LicenseManager/FrontEnd` an IIS Application and publish `LicenseManagerFrontendHost` there.

## Do Not Do These Things

- Do not upload `node_modules` to FTP.
- Do not publish Angular source files to FTP.
- Do not commit FTP passwords.
- Do not hard-code secrets in `.csproj`, `appsettings.json`, `.pubxml`, or Angular files.
- Do not change the backend API behavior unless required for the frontend API base URL.
- Do not remove the existing backend project or existing frontend project.

## Optional Alternative: Serve Angular from Existing Backend

If the intended deployment is one IIS application at `/LicenseManager`, Antigravity may instead modify the existing backend project to publish the Angular output under:

```text
LicenseManagerBackend/wwwroot/FrontEnd/
```

and configure ASP.NET Core fallback for `/FrontEnd/*` routes.

This alternative is valid only if the desired publish target is the backend application, not a separate `/FrontEnd` application.

For the current request, prefer the separate `LicenseManagerFrontendHost` project because it gives the frontend its own Visual Studio publish entry.
