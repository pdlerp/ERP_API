# ERP_API

Login-only copy of the uploaded HRMAPI source.

Open ERP_API.sln. The original .NET 6 target, NuGet packages, DapperContext<T>,
ServiceList, login interface, login response model, database connection settings,
and GET routes have been retained. Non-login features have been removed.

Development profile: ERP_API
HTTP: http://localhost:5257
HTTPS: https://localhost:7257
Swagger: /swagger
GET /api/login
GET /api/login/getloginuser/{username}/{password}/{apkVersion}
APK protocol version: V0002; application version: 2.0.0.

The original IsAllowHRMApp field is returned for compatibility; the API does
not use it as a login filter. ERP_APP can ignore the field. ProjectID remains 3.

The previous POST-based ERP_APP integration is NOT compatible with this exact
GET contract; the mobile client must call the GET endpoint instead.
No ERP_APP files are included or changed.

Security warning: this copy intentionally retains the existing legacy login
logic, including its shared-password bypass, interpolated SQL, reversible
password encoding, and credentials in a GET URL. Do not expose this API in
production without fixing these issues. appsettings.json contains the original
database connection settings, including a password; keep the archive private,
rotate credentials, and do not commit them to source control. .NET 6 is
out of support. Use a supported framework for production.

Only startup correction beyond renaming and removing unrelated features:
removed AllowCredentials() from the wildcard CORS policy (an invalid
combination). No CORS middleware was added. Development ports and solution
GUIDs are separate to avoid collisions with HRMAPI.

Static inspection only; no .NET SDK or database available for compilation
or authentication testing.
# ERP_API
