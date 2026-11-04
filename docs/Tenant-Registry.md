# Tenant Registry On-Disk Contract

This document is the stable contract between the Sync Service Worker and the future cloud management GUI.

Root directory (default):

`C:\ProgramData\Dentrooper360\SyncService\`

## Host files

| Path | Purpose |
|------|---------|
| `service-config.json` | Host deployment mode, optional host SQL fields, optional `maxConcurrentTenants` |
| `tenants.json` | Index of configured tenants (Cloud). Created empty by a Cloud Wizard install |
| `tenants\` | Per-tenant folders |

On-premise installs keep using the root `service-config.json` + `runtime-sql-secret.bin` layout and do not require `tenants.json`.

## `tenants.json`

```json
{
  "tenants": [
    {
      "customerId": "3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73",
      "enabled": true,
      "directory": "3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73",
      "productId": "dentrooper360"
    }
  ]
}
```

| Field | Required | Notes |
|-------|----------|-------|
| `customerId` | yes | Clinic customer GUID string |
| `enabled` | no | Defaults to `true` |
| `directory` | no | Folder name under `tenants\`, or absolute path. Defaults to `customerId` |
| `productId` | no | Overridden by `tenant-config.json` when present |

The Worker hot-reloads this index. The GUI may add/update/remove entries without restarting the service.

## Per-tenant folder

`tenants\{directory}\`

| File | Writer | Protection |
|------|--------|------------|
| `tenant-config.json` | GUI / ops | ACL (Admins, SYSTEM, service account) |
| `runtime-sql-secret.bin` | GUI / ops | DPAPI LocalMachine + ACL |
| `clinic-api-secret.bin` | GUI / ops | DPAPI LocalMachine + ACL |
| `clinic-core-refresh.bin` | Worker only | DPAPI LocalMachine |

### `tenant-config.json`

```json
{
  "server": "sql.example",
  "database": "ClinicCore",
  "runtimeSqlLogin": "sync_...",
  "clinicApiUrl": "https://clinic.example/",
  "productId": "dentrooper360"
}
```

Cloud tenants must supply a DPAPI `clinic-api-secret.bin` in the tenant folder. Incomplete tenants are skipped with a warning (no shared appsettings API key fallback).

## ACL requirements for the GUI

When creating or updating tenant folders, apply the same ACL model as the Wizard:

- Administrators: FullControl
- SYSTEM: FullControl
- `NT SERVICE\Dentrooper360SyncService`: ReadAndExecute

Protect the tenant directory and each secret file. Do not leave secrets world-readable.

## Empty Cloud install

A Cloud Wizard install:

1. Writes host `service-config.json` with `deploymentMode: Cloud`
2. Creates `tenants\` and `tenants.json` with `{ "tenants": [] }`
3. Applies ACLs to the new layout

The service then idles until the management GUI registers tenants.
