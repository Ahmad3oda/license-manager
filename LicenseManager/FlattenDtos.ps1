 = 'c:\Projects\LicenseManager\LicenseManagerBackend\Application\DTOs'
 = Get-ChildItem -Path  -Directory

foreach ( in ) {
     = Get-ChildItem -Path .FullName -Filter '*.cs'
    if (.Count -eq 0) { continue }
    
     = @()
     = @()
    
    foreach ( in ) {
         = Get-Content .FullName
         = False
         = 0
        
        for ( = 0;  -lt .Count; ++) {
             = []
            
            if ( -match '^\s*using\s+') {
                 += 
                continue
            }
            
            if ( -match '^\s*namespace\s+LicenseManagerBackend\.Application\.DTOs') {
                 = True
                continue
            }
            
            if () {
                if ( -match '\{' -and  -eq 0) {
                     = 1
                    continue
                }
                
                if ( -match '\{') { ++ }
                if ( -match '\}') { -- }
                
                if ( -eq 0) {
                     = False
                    continue
                }
                
                 += 
            }
        }
    }
    
     =  | Select-Object -Unique | Sort-Object
    
     = Join-Path  (.Name + 'Dtos.cs')
    
     = @()
     += 
     += ''
     += 'namespace LicenseManagerBackend.Application.DTOs'
     += '{'
     += 
     += '}'
    
     | Set-Content 
    
    Remove-Item -Path .FullName -Recurse -Force
}
