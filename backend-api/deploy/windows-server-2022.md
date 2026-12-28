# Deploy Clinic.Api on Windows Server 2022 (IIS)

Public URL: `https://mobile.dentrooper.com`  
Runtime: **.NET 9** (framework-dependent; install the .NET 9 Hosting Bundle)  
SQL Server: **same machine** as IIS  

Note: the API targets `net9.0` with EF Core 9. Install only the **.NET 9** Hosting Bundle on the server.

## 1. DNS

Point `mobile.dentrooper.com` (A/AAAA) at this Windows Server’s public or private IP, as required by your network.

## 2. Install the .NET 9 Hosting Bundle

1. Download the [.NET 9 ASP.NET Core Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/9.0).
2. Install it on the server.
3. Run `iisreset` (or reboot) so IIS loads the ASP.NET Core Module (ANCM).

Confirm:

```powershell
dotnet --list-runtimes
# Expect Microsoft.AspNetCore.App 9.x and Microsoft.NETCore.App 9.x
```

## 3. Publish from a build machine

From the repo:

```powershell
cd backend-api\deploy
.\publish-iis.ps1
# Optional: copy to a share the server can reach
.\publish-iis.ps1 -Destination '\\fileserver\deploy\clinic-api'
```

Or:

```powershell
dotnet publish ..\src\Clinic.Api\Clinic.Api.csproj -c Release -p:PublishProfile=IIS-Mobile
```

Copy the contents of `src\Clinic.Api\bin\Release\net9.0\publish\` to the site physical path on the server (example: `C:\inetpub\Clinic.Api`).

## 4. IIS site and app pool

1. Create an **Application Pool**:
   - Name: e.g. `ClinicApi`
   - .NET CLR version: **No Managed Code**
   - Pipeline: Integrated
2. Create a **Website**:
   - Name: e.g. `mobile.dentrooper.com`
   - Physical path: publish folder (e.g. `C:\inetpub\Clinic.Api`)
   - Binding: **https**, port **443**, host name `mobile.dentrooper.com`
   - Select the TLS certificate for `mobile.dentrooper.com` from the Windows certificate store
   - Assign the app pool created above
3. Set the site/app environment:

```powershell
# Example: set on the app pool (IIS Configuration Editor / appcmd also work)
# ASPNETCORE_ENVIRONMENT = Production
```

In IIS Manager → site → **Configuration Editor** → `system.webServer/aspNetCore` → `environmentVariables`, add:

| Name | Value |
|------|--------|
| `ASPNETCORE_ENVIRONMENT` | `Production` |

## 5. Secrets and local SQL (server only — do not commit)

Configure via environment variables on the app pool/site, or a protected server-only `appsettings.Production.json`.

| Setting | Example |
|---------|---------|
| `ConnectionStrings__DefaultConnection` | `Server=localhost;Database=<DbName>;Trusted_Connection=True;TrustServerCertificate=True;` |
| `Jwt__CoreSigningKey` | ≥ 32 UTF-8 bytes (distinct from `Jwt__DeviceSigningKey`) |
| `Jwt__DeviceSigningKey` | ≥ 32 UTF-8 bytes (distinct from `Jwt__CoreSigningKey`) |
| `X_API_KEY` or `Crm__ApiKey` | CRM API key. Leave `Crm:ApiKey` empty in appsettings. |

### Windows auth + app pool identity

If the connection string uses `Trusted_Connection=True`:

1. Create a SQL login for `IIS APPPOOL\ClinicApi` (match your app pool name).
2. Map it to the database with the required roles (read/write as needed).

Do **not** expose SQL Server on the public firewall; keep it local-only.

## 6. Firewall

- Allow inbound **TCP 443** for the API.
- Do not open SQL ports (1433) to the internet.

## 7. Smoke test

After the site starts:

```text
https://mobile.dentrooper.com/
```

Hit a known API route (auth or health). Check Windows Event Log / stdout logs under the site’s `logs` folder if ANCM stdout logging is enabled.

## 8. Mobile app (production builds)

A release build uses `https://mobile.dentrooper.com` when `EXPO_PUBLIC_API_URL` is unset. Set the variable only to a public HTTPS URL:

```bash
EXPO_PUBLIC_API_URL=https://mobile.dentrooper.com
```

HTTP and development hosts (localhost, LAN addresses, tunnels) are ignored. The release build still opens and calls `https://mobile.dentrooper.com`. Android release builds disallow cleartext traffic. See `mobile-app/src/constants/apiBaseUrl.ts`.
