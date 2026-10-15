$dtosPath = 'c:\Projects\LicenseManager\LicenseManagerBackend\Application\DTOs'
$directories = Get-ChildItem -Path $dtosPath -Directory

foreach ($dir in $directories) {
    $files = Get-ChildItem -Path $dir.FullName -Filter '*.cs'
    if ($files.Count -eq 0) { continue }
    
    $usings = @()
    $classContents = @()
    
    foreach ($file in $files) {
        $content = Get-Content -Path $file.FullName -Raw
        
        $matches = [regex]::Matches($content, '(?m)^\s*using\s+[\w\.]+;\s*$')
        foreach ($match in $matches) {
            $usings += $match.Value.Trim()
        }
        
        $namespaceMatch = [regex]::Match($content, 'namespace\s+LicenseManagerBackend\.Application\.DTOs[\w\.]*')
        if ($namespaceMatch.Success) {
            $openBraceIndex = $content.IndexOf('{', $namespaceMatch.Index)
            $closeBraceIndex = $content.LastIndexOf('}')
            
            if ($openBraceIndex -ne -1 -and $closeBraceIndex -ne -1 -and $closeBraceIndex -gt $openBraceIndex) {
                $innerContent = $content.Substring($openBraceIndex + 1, $closeBraceIndex - $openBraceIndex - 1)
                $classContents += $innerContent
            }
        }
    }
    
    $catName = $dir.Name
    $outFileName = $catName + 'Dtos.cs'
    
    if ($catName -eq 'Authentication') { $outFileName = 'AuthDtos.cs' }
    if ($catName -eq 'LicenseRequests') { $outFileName = 'LicenseRequestDtos.cs' }
    if ($catName -eq 'Licenses') { $outFileName = 'LicenseDtos.cs' }
    if ($catName -eq 'ContractTemplates') { $outFileName = 'ContractTemplateDtos.cs' }
    if ($catName -eq 'SerialNumbers') { $outFileName = 'ClientSerialNumberDtos.cs' }
    if ($catName -eq 'Contracts') { $outFileName = 'ContractDtos.cs' }
    if ($catName -eq 'Products') { $outFileName = 'ProductDtos.cs' }
    if ($catName -eq 'Roles') { $outFileName = 'RoleDtos.cs' }
    if ($catName -eq 'Users') { $outFileName = 'UserDtos.cs' }
    if ($catName -eq 'Clients') { $outFileName = 'ClientDtos.cs' }
    if ($catName -eq 'Permissions') { $outFileName = 'PermissionDtos.cs' }
    if ($catName -eq 'Common') { $outFileName = 'CommonDtos.cs' }
    if ($catName -eq 'Dashboard') { $outFileName = 'DashboardDtos.cs' }
    if ($catName -eq 'Settings') { $outFileName = 'SettingsDtos.cs' }
    if ($catName -eq 'Stats') { $outFileName = 'StatsDtos.cs' }
    
    $uniqueUsings = $usings | Select-Object -Unique | Sort-Object
    
    $outFileContent = ($uniqueUsings -join "`r`n") + "`r`n`r`nnamespace LicenseManagerBackend.Application.DTOs`r`n{`r`n" + ($classContents -join "`r`n") + "`r`n}`r`n"
    
    Set-Content -Path (Join-Path $dtosPath $outFileName) -Value $outFileContent
    
    Remove-Item -Path $dir.FullName -Recurse -Force
}

$globalUsingsPath = 'c:\Projects\LicenseManager\LicenseManagerBackend\GlobalUsings.cs'
$globalLines = Get-Content $globalUsingsPath | Where-Object { $_ -notmatch 'LicenseManagerBackend\.Application\.DTOs\.' }

$hasBaseDto = $false
foreach ($line in $globalLines) {
    if ($line -match 'global using LicenseManagerBackend\.Application\.DTOs;') {
        $hasBaseDto = $true
        break
    }
}

if (-not $hasBaseDto) {
    $globalLines = @('global using LicenseManagerBackend.Application.DTOs;') + $globalLines
}

Set-Content -Path $globalUsingsPath -Value $globalLines
