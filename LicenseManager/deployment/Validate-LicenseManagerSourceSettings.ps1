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
