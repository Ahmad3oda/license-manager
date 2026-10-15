$port = 5166

# Kill LicenseManager.exe to prevent file lock issues
Write-Host "Killing LicenseManager.exe to prevent locks..."
Stop-Process -Name "LicenseManager" -Force -ErrorAction SilentlyContinue

$connections = Get-NetTCPConnection -LocalPort $port -ErrorAction SilentlyContinue

if ($connections) {
    $pids = $connections.OwningProcess | Select-Object -Unique
    Write-Host "Killing process(es) on port ${port}: $pids"
    Stop-Process -Id $pids -Force
    Write-Host "Port $port cleared."
} else {
    Write-Host "No process is running on port $port."
}
