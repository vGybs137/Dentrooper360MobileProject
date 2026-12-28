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
| `directory` | no | Folder name under `tenants\`, or absolute path. Defaults to `customerId`. Two tenants must not resolve to the same folder or to nested folders; the Manager rejects that on save and the Worker skips the overlapping entry. |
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
| `core-installation.json` | Worker only | ACL inherited from the tenant directory |

On-premise installs keep `clinic-core-refresh.bin` and `core-installation.json` in the root directory, which is their tenant configuration directory.

### `clinic-core-refresh.bin`

DPAPI LocalMachine-protected JSON, replaced atomically (temporary file in the same directory, then rename). Format version 2:

```json
{
  "format_version": 2,
  "refresh_token": "<opaque Core refresh credential>",
  "customer_id": "3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73",
  "product_id": "dentrooper360",
  "installation_id": "0f8fad5b-d9cb-469f-a165-70867728950e",
  "state": "active",
  "blocked_reason": null,
  "updated_at": "2026-12-24T10:00:00+00:00"
}
```

| `state` | Meaning |
| --- | --- |
| `active` | `refresh_token` is the current Core refresh credential. `installation_id` is null for a session migrated from a legacy file that is not yet bound to this installation. |
| `blocked` | No credential is stored. `blocked_reason` holds the backend error code. The Worker does not provision automatically until the file is deleted by saving the tenant or host in the Manager (works both while the Windows Service is running via `InvalidateCaches` and while stopped via `ClinicRefreshStateStore`). |

Files without `format_version` are the legacy format (`refresh_token`, `customer_id`, `product_id`). They are migrated on first use. A file that cannot be unprotected or parsed stops authentication for that tenant; it is not overwritten.

### `core-installation.json`

```json
{ "installation_id": "0f8fad5b-d9cb-469f-a165-70867728950e", "created_at": "2026-12-24T10:00:00+00:00" }
```

Created once per tenant directory and sent as `installationId` during Core provisioning. It is an identifier, not a secret and not proof of authorization. It survives credential resets. An invalid file stops authentication for that tenant instead of being regenerated, because a new identifier would not match existing Core sessions.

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

### Clinic credential resolution (current behavior)

`TenantClinicSettingsResolver.Resolve` chooses the Clinic URL and API key for a tenant at sync time. A tenant value wins when it is accepted. Otherwise the resolver uses host configuration.

| Setting | Tenant value used when present | Otherwise |
| --- | --- | --- |
| URL | `clinicApiUrl` when `ClinicEndpoint.Accept` accepts it (HTTPS, or HTTP only for a loopback host) | Host `Clinic:BaseUrl`, under the same acceptance rules |
| API key | DPAPI `clinic-api-secret.bin` in the tenant directory, when the file exists and unprotects to a non-whitespace key | Host `Clinic:ApiKey` |

`Clinic:ApiKey` is host configuration. `ClinicSettings` copies `X_API_KEY` into `Clinic:ApiKey` when configuration has no key. `Clinic__ApiKey` is loaded with the other environment variables. No compiled secret is substituted.

A missing `clinic-api-secret.bin` does not remove the tenant from the registry. `Resolve` uses host `Clinic:ApiKey` when the tenant secret is absent. If that host key is also missing, or the URL is not accepted, `ClinicSyncEngine` does not start the run and reports that the Clinic API is not configured. If the secret file exists but cannot be read, `ReadClinicApiKey` throws and does not fall back.

The registry still skips an index entry with no customer id, a missing tenant directory, or a missing or unreadable `tenant-config.json`. An enabled tenant that lacks server, database, or runtime SQL login stays in the full list, is excluded from the enabled list, and is logged with a warning. That database check is separate from the Clinic API key.

**Intended policy, not current behavior.** Requiring a tenant Clinic API key and refusing the host `Clinic:ApiKey` fallback is not what `Resolve` does. That difference is ISSUE-023 and stays deferred. This document does not change the fallback.

## ACL requirements for the GUI

When creating or updating tenant folders, apply the same ACL model as the Wizard (`ProgramDataAcl.Protect`):

- Administrators: FullControl
- SYSTEM: FullControl
- `NT SERVICE\Dentrooper360SyncService`:
  - `Modify` (`serviceWritable: true`) on `tenants\`, each `tenants\{directory}\` folder, and `first-sync.state.json` so the Worker can atomically write `clinic-core-refresh.bin`, `core-installation.json`, and sync checkpoint files.
  - `ReadAndExecute` on static configuration and operator-managed secret files (`service-config.json`, `tenants.json`, `tenant-config.json`, `runtime-sql-secret.bin`, `clinic-api-secret.bin`).

Protect the tenant directory and each secret file. Do not leave secrets world-readable. Uninstalling via the Wizard (`RuntimeConfigStore.DeleteRuntimeFiles`) removes `service-config.json`, `runtime-sql-secret.bin`, `clinic-api-secret.bin`, `clinic-core-refresh.bin`, `core-installation.json`, `first-sync.state.json`, `photo-sync.state.json`, `tenants.json`, and `tenants\`.

## Empty Cloud install

A Cloud Wizard install:

1. Writes host `service-config.json` with `deploymentMode: Cloud`
2. Creates `tenants\` and `tenants.json` with `{ "tenants": [] }`
3. Applies ACLs to the new layout

The service then idles until the management GUI registers tenants.
