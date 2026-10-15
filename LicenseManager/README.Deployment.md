# Deployment Topology

- Backend publish target: `/Backend`
- Backend URL: `http://172.16.0.77/LicenseManager/Backend/`
- Frontend publish target: `/FrontEnd`
- Frontend URL: `http://172.16.0.77/LicenseManager/FrontEnd/`
- Frontend API base: `/LicenseManager/Backend/api`
- Frontend Angular base href: `/LicenseManager/FrontEnd/`
- Backend `FrontendSettings:BaseUrl`: `http://172.16.0.77/LicenseManager/FrontEnd`

## Validation

Run these scripts from the project root to validate settings and deployments:

```powershell
powershell -ExecutionPolicy Bypass -File deployment/Validate-LicenseManagerSourceSettings.ps1
powershell -ExecutionPolicy Bypass -File deployment/Validate-LicenseManagerDeployment.ps1
```
