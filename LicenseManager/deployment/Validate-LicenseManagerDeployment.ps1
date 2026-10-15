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
