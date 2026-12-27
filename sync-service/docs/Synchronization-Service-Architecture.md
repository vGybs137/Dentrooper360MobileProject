# Dentrooper 360 Synchronization Service Architecture

This document records both the running service and the intended operational design. **Current behavior** is what the source does today. **Intended design** is not current behavior. Current type names are the names in source: `ClinicSyncEngine`, `CoreFirstSyncOrchestrator`, and `IPersonPhotoSyncOrchestrator.StartAsync`.

## 1. Service Overview

The **Dentrooper 360 Synchronization Service** is a Windows background service responsible for executing and managing synchronization between the **Dentrooper 360 mobile database** and the **Core Clinic System**.

The service operates independently of the local management interface and is designed to support two deployment models:

* **On-Premise Deployment** — the service is installed within a clinic environment and manages synchronization for a single tenant.
* **Cloud Deployment** — a service instance can manage synchronization for multiple tenants concurrently.

**Current behavior.** Scheduling, the per-tenant execution lock, and run coordination live in the Sync project (`MultiTenantSyncScheduler`, `TenantSyncCoordinator`, `ISyncEngine`). The concrete engine lives in the Worker project. `ClinicSyncEngine` implements `ISyncEngine` and coordinates Clinic authentication, first sync (`CoreFirstSyncOrchestrator`), person photos (`IPersonPhotoSyncOrchestrator.StartAsync`), pull, acknowledgement, and push.

`ClinicSyncEngine.RunAsync` resolves the tenant registration, clinic settings, and database, then opens a `TenantRuntimeAccessor` scope. Inside that scope it calls `authSession.EstablishAsync(customerId, productId)` on every run (an in-memory no-op while the tenant's access token is fresh and bound, and an upfront refresh/provision/block check otherwise), so provisioning and refresh always use the tenant's Clinic URL and API key before first-sync or pull/push begins. If authentication fails, the run fails and no sync request is sent. It then:

1. Runs first sync when the first-sync checkpoint is not completed. A failed first sync does not skip incremental sync. If incremental sync then succeeds, the run result is still failed.
2. Calls `StartAsync` when the first-sync checkpoint is completed. That call is not awaited (`_ = photoSyncOrchestrator.StartAsync(...)`). Pull, acknowledgement, and push continue in the same run.
3. Runs pull. Acknowledgement runs when that pull succeeds and returns changes. Push runs unless pull or acknowledgement stopped the run.

**Intended design.** The service still decides when a tenant runs, and the engine still decides how tenant data is synchronized. The running engine type remains `ClinicSyncEngine`.

### Core authentication (current behavior)

Each tenant has one `CoreAuthSessionService`, cached by `TenantAuthSessionProvider` and keyed by customer id. Its network calls and credential writes are serialized by a per-tenant gate. `ClinicApiClient` attaches a Core access JWT only inside a tenant runtime scope, and only when the token was issued for the request's `customer_id`. There is no host-wide session.

| Step | Behavior |
| --- | --- |
| Provisioning | `GET api/auth/verify-customer` with the tenant `X-Api-Key`, `customerId`, `productId` and the tenant's persisted `installationId`. Used when no credential exists, or when the Core session expired naturally. |
| Refresh | `POST api/auth/refresh` with the opaque refresh credential. Every response rotates it, and the rotated value is persisted before it is used again. Once an HTTP refresh starts under the per-tenant gate, it uses a bounded completion timeout so a background caller's short slice timer (such as historical photo sync) cannot abort reading a committed single-use rotation. |
| Scheduling | The lifetime is `expires_at` minus the server `Date` header. Refresh is due after 80% of that lifetime (48 minutes for the 60-minute access token). The token is not used after `lifetime - min(2 minutes, lifetime / 10)`. A failed proactive refresh keeps the current token. |
| Rejected request | One renewal per rejected token, then one retry. If another request already renewed the token, the newer token is reused. A renewed token that is rejected again starts the backoff instead of another rotation. A `403` is never renewed. |

Failure handling is decided by the backend `errors[].code`:

| Codes | Result |
| --- | --- |
| `ACCESS_TOKEN_EXPIRED`, `INVALID_ACCESS_TOKEN` | Refresh once |
| `REFRESH_TOKEN_EXPIRED`, `SESSION_EXPIRED` | Natural expiry: provision a new session |
| `SESSION_REVOKED`, `REFRESH_TOKEN_REUSE_DETECTED`, `INVALID_REFRESH_TOKEN`; provisioning `CUSTOMER_INVALID`, `INVALID_API_KEY`, `AUTHENTICATION_REQUIRED` | Persisted block. No automatic provisioning, including after a restart |
| No response, `408`, `429`, `5xx`, `CUSTOMER_VALIDATION_UNAVAILABLE` | Transient: credentials are kept. Retries back off from 30 seconds, doubling up to 15 minutes |
| Anything else | Fails the operation without changing credentials, with the same backoff |

A blocked tenant is reset by the operator. Saving the tenant or host in the Manager clears any blocked `clinic-core-refresh.bin` on disk (`ClinicRefreshStateStore`) even when the Windows Service is stopped, and sends `InvalidateCaches` when the service is running, which reloads `ITenantRegistry` and calls `TenantAuthSessionProvider.RemoveAsync`. Reset and tenant removal first attempt `POST /api/auth/logout` with the stored Core refresh credential (2-second timeout). Local deletion still proceeds when the network call fails, the clinic URL is missing, or the credential is already blocked; the previous server session then ends at the 90-day inactivity limit. In-flight renewals are discarded before the file is deleted. The installation identifier is kept.

Legacy credential files (no `format_version`) are migrated on first use. A legacy refresh JWT is not sent; a new installation-bound session is provisioned and the legacy file is replaced only on success. A legacy opaque credential is refreshed, then opportunistically replaced by an installation-bound session (keeping the working unbound session if provisioning fails, e.g., when a provisioning key was rotated), and the old session is revoked through `POST api/auth/logout` (best effort).

Known limitations are recorded in `docs/maintenance/known-issues.md` (ISSUE-066 and ISSUE-067). Tenant directories that overlap are rejected or skipped so two customers cannot share `clinic-core-refresh.bin`. Provisioning still needs only the shared Clinic API key, so a revoked installation cannot be prevented from provisioning again by anyone who holds that key (ISSUE-066).

---

## 2. Responsibilities

| Responsibility                    | Description                                                                                                                               |
| --------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| **Installation & Provisioning**   | Configures the service and provisions the database access required by the service.                                                        |
| **Tenant Management**             | Maintains the configuration and execution context of each tenant.                                                                         |
| **Scheduling**                    | Sync `MultiTenantSyncScheduler` decides when a tenant runs. Scheduling does not live in `ClinicSyncEngine`.                            |
| **License Validation**            | Verifies that a tenant is licensed before synchronization begins.                                                                         |
| **Database Access**               | Establishes tenant-specific connections using restricted database credentials.                                                            |
| **Synchronization Orchestration** | Sync `TenantSyncCoordinator` invokes Worker `ClinicSyncEngine` and controls the run lock and result.                                  |
| **Batch Processing**              | Processes large synchronization workloads in bounded batches rather than a single large payload.                                          |
| **Concurrency Control**           | Allows multiple tenants to synchronize concurrently while preventing conflicting synchronization runs for the same tenant.                |
| **Failure Isolation**             | Ensures that a failure affecting one tenant does not terminate synchronization for other tenants.                                         |
| **Recovery**                      | **Current behavior:** first-sync and person-photo checkpoints are files. Run history is in-memory and is not a resume store. **Intended design:** durable run recovery. |
| **Monitoring**                    | Records synchronization status, results, errors, and service health information.                                                          |
| **Management IPC**                | Provides a communication mechanism for the local management application without making the GUI responsible for synchronization execution. |

---

## 3. Deployment Models

The service uses the same runtime architecture in both deployment models.

### On-Premise

```text
Clinic
│
├── Core Database
│
├── Dentrooper 360 Agent
│   ├── Synchronization Service
│   ├── Sync Engine
│   └── Local Management GUI
│
└── Mobile Devices
```

**Current behavior.** The "Sync Engine" box in the sketch above is `ClinicSyncEngine` inside the Windows service process, not a separate program. The local management GUI is Manager, talking to the service over IPC.

An on-premise installation is associated with a **single tenant**. The service communicates with the clinic's Core database and performs synchronization according to the configured schedule. The same tenant-aware scheduler is used when only one tenant is registered.

### Cloud

```text
                 ┌── Tenant A ── Core DB
                 │
Synchronization ├── Tenant B ── Core DB
Service         │
                 ├── Tenant C ── Core DB
                 │
                 └── Tenant D ── Core DB
```

A cloud deployment can manage multiple tenants from the same service instance.

Each tenant has an independent synchronization context, database connection, synchronization state, license state, and execution lock.

**A tenant must never be able to access another tenant's configuration, database connection, synchronization state, or data.**

Tenant registration for Cloud is file-based under ProgramData (`tenants.json` + `tenants\{id}\`). See [Tenant-Registry.md](Tenant-Registry.md) for the on-disk contract used by the Worker and the future management GUI.

---

## 4. Installation & Provisioning

Installation is treated as a separate provisioning phase rather than something performed every time the service starts.

During installation, the service:

1. Installs the Windows Service.
2. Determines the deployment configuration.
3. Registers or provisions the required tenant configuration.
4. Configures database connectivity.
5. Creates or configures the dedicated SQL service account.
6. Deploys the required stored procedures.
7. Grants only the database permissions required by the service.
8. Verifies the resulting permissions and connectivity.
9. Stores the required service configuration.
10. Registers the service as a Windows background service.

The SQL account used by the synchronization service should follow the **principle of least privilege**.

The service should not receive unrestricted access to the Core database.

Instead, its database access should be limited to the stored procedures required to perform synchronization operations.

```text
Service SQL Account
        │
        ├── EXECUTE → Required Stored Procedure A
        ├── EXECUTE → Required Stored Procedure B
        ├── EXECUTE → Required Stored Procedure C
        └── EXECUTE → Required Stored Procedure D

        ✕ Direct table access
        ✕ Unrestricted SELECT
        ✕ Unrestricted INSERT
        ✕ Unrestricted UPDATE
        ✕ Unrestricted DELETE
```

This provides an additional security boundary between the synchronization service and the Core database.

---

## 5. Runtime Architecture

Once installation is complete, the Windows Service operates independently of the management GUI.

At startup, it initializes:

* Tenant registry/configuration
* Synchronization scheduler
* Database connection infrastructure
* License validation infrastructure
* Synchronization state/recovery infrastructure
* Concurrency control
* Monitoring and health reporting
* IPC communication for the management application

The service then enters its normal scheduling loop.

```text
Windows Service
       │
       ▼
Initialize Runtime
       │
       ▼
Load Tenants
       │
       ▼
Start Scheduler
       │
       ▼
Select Eligible Tenant
       │
       ▼
Execute Sync
       │
       ▼
Record Result
       │
       ▼
Return to Scheduler
```

The service does **not** depend on the GUI remaining open.

---

## 6. Tenant Isolation

Tenant isolation is one of the service's primary architectural responsibilities.

**Current behavior.** The record passed into `ISyncEngine.RunAsync` is:

```text
TenantSyncContext
├── CustomerId
├── TenantCode
└── SyncRunId
```

`TenantSyncContext` does not carry `CoreDatabaseContext`. `ForTenant` uses the customer id when the tenant code is blank and sets `SyncRunId` to `Guid.Empty`. `BeginRun` assigns a new `SyncRunId`.

Handlers do not receive the database on that record. `ClinicSyncEngine` calls `TenantRuntimeAccessor.Begin` for the run. `TenantRuntimeAccessor` stores the active `TenantRuntime` in `AsyncLocal` state. `TenantScopedCoreDatabase` and `ClinicApiClient` read that current runtime. Singleton SQL and Clinic HTTP access therefore use the ambient tenant for the scope. Pull, push, and first-sync handlers reach the tenant database through `ICoreDatabase`, which is that scoped database.

Passing an explicit tenant execution context through the handlers, instead of `AsyncLocal` state, is **intended design** and stays deferred (SS-DEC-002). Runtime is unchanged.

**Intended design.** The richer context below is not the current record:

```text
TenantSyncContext (intended)
├── CustomerId
├── TenantCode
├── SyncRunId
└── CoreDatabaseContext
```

The intended rule is that synchronization code receives tenant and database context explicitly and does not rely on ambient current-tenant state.

For cloud deployments, each tenant should also have an independent:

* Database connection
* Synchronization state
* Sync run
* Batch sequence
* License state
* Execution lock
* Error/result collection

---

## 7. Scheduling & Concurrency

The scheduler determines which tenants are eligible for synchronization.

For example:

```text
                    Scheduler
                       │
          ┌────────────┼────────────┐
          ▼            ▼            ▼
       Tenant A     Tenant B     Tenant C
          │            │            │
       Syncing      Syncing       Waiting
```

Multiple tenants may synchronize concurrently, subject to a configured concurrency limit.

However, **only one synchronization run should execute for a particular tenant at a time**.

Therefore:

> **Parallel between tenants, serialized within a tenant.**

For example, with a concurrency limit of four:

```text
Tenant A ── Syncing
Tenant B ── Syncing
Tenant C ── Syncing
Tenant D ── Syncing

Tenant E ── Waiting
Tenant F ── Waiting
```

This prevents a slow tenant from blocking the entire service while also preventing two synchronization processes from modifying the same tenant simultaneously.

---

## 8. License Validation

Before starting synchronization for a tenant, the service validates the tenant's license.

```text
Tenant Selected
      │
      ▼
License Validation
      │
 ┌────┴────┐
 ▼         ▼
Valid     Invalid
 │           │
 ▼           ▼
Sync       Skip
```

The sketch shows valid versus invalid only. Unavailable is a separate deny, described below, and it also skips the tenant.

**Current behavior.** `MultiTenantSyncScheduler` calls `TenantLicenseSyncEligibility.EvaluateAsync` before the coordinator runs the engine. When `CanSync` is false, the scheduler records the denial and skips that tenant. It does not start `ClinicSyncEngine`.

`TenantLicenseSyncEligibility` maps the license check as follows:

| Condition | Result |
| --- | --- |
| `LicenseValidationStatus.Valid` | Allow. `LicenseResultCache` keeps that allow result for five minutes (`CacheDuration`). A later call inside that window returns the cached allow without validating again. |
| `LicenseValidationStatus.Invalid` | Deny, reason `License is not valid.` The cache does not store this result, and any cached entry for the tenant is removed. |
| `LicenseValidationStatus.Unavailable` | Deny, reason `License validation is temporarily unavailable.` The cache does not store this result. The scheduler skips the tenant. |
| Any other status | Deny. |
| The tenant database cannot be opened | Deny. |
| Validation throws, other than cancellation | Deny. Cancellation is rethrown. |

Unavailable and invalid are different reasons, and both deny. There is no grace period that lets synchronization run after license validation returns unavailable. A cached valid result is only a five-minute reuse of an earlier allow. It is not a grace period for a licensing outage.

**Intended design.** A controlled grace period that would continue synchronization while licensing is temporarily unavailable is not implemented.

---

## 9. Batch Synchronization

After the tenant passes license eligibility, `TenantSyncCoordinator` assigns a run id, takes the per-tenant lock, and calls `ISyncEngine.RunAsync`. The registered engine is Worker `ClinicSyncEngine`.

**Current behavior.** Sync coordinates the run. `ClinicSyncEngine` performs authentication, first sync, the non-awaited photo `StartAsync`, pull, acknowledgement, and push, as described in section 1.

**Intended design.** The service remains the owner of when a run is allowed. The engine remains the owner of table processing. The diagram below is that split, with the running engine named `ClinicSyncEngine`.

Conceptually:

```text
Synchronization Service
        │
        ▼
TenantSyncCoordinator
        │
        ▼
ClinicSyncEngine
        │
        ├── Request data
        ├── Validate records
        ├── Process changes
        ├── Apply changes
        └── Produce results
```

This separation is important because the service should not become tightly coupled to individual synchronization tables or business rules.

Large synchronization operations are divided into bounded batches.

Instead of:

```text
10,000 records
       │
       ▼
One huge payload
       │
       ▼
Process everything
```

the service operates more like:

```text
Batch 1 → Process → Commit
Batch 2 → Process → Commit
Batch 3 → Process → Commit
Batch 4 → Process → Commit
...
```

**Intended design.** The field list below is not one current batch record. Runs do carry identifiers such as `SyncRunId`, customer id, and `BatchId` on the phases that use them. `SequenceNumber` in this list is not a current `TenantSyncContext` or run-history field.

For example:

```text
SyncRunId
CustomerId
BatchId
SequenceNumber
BatchSize
StartedAt
CompletedAt
Status
```

This provides better control over memory consumption, transaction size, error handling, monitoring, and recovery.

---

## 10. Recovery

**Current behavior.** Run history is `InMemorySyncStatusStore`, registered as `ISyncStatusStore`. It keeps in-flight runs, the last eligibility result, the last run result, and a bounded history list in process memory. The default history limit is 100 entries. That history is not written to disk. A process restart drops it. Manager activity read from this store does not survive restart.

First-sync progress (`FileCoreFirstSyncStateStore`) and person-photo progress (`FilePhotoSyncStateStore`) are separate checkpoint files. They are not the run-history store.

**Intended design.** The diagram below describes a durable per-batch run that can be resumed after restart. That durable run history is not implemented. `InMemorySyncStatusStore` does not provide it.

If the service stops unexpectedly:

```text
Batch 1 ✓
Batch 2 ✓
Batch 3 ✓
Batch 4 ✗
       │
       ▼
Service stops
```

**Intended design.** After restarting, a future store could recover the previous run and continue from the last durable batch where the synchronization design permits it. That recovery is not current behavior. Current run history does not survive process restart. Checkpoint files for first sync and person photos can still show how far those separate flows had progressed.

---

## 11. Failure Isolation

A failure for one tenant must not terminate the entire service.

For example:

```text
Tenant A → Success
Tenant B → Database Error
Tenant C → Success
Tenant D → License Invalid
Tenant E → Success
```

The service records the failures for Tenant B and Tenant D while allowing the other tenants to continue operating.

The service itself should only terminate when a **service-level failure** makes continued execution unsafe.

Tenant-level failures should remain isolated to the affected tenant.

---

## 12. Monitoring

**Current behavior.** `InMemorySyncStatusStore` records a `SyncRunHistoryEntry` in process memory: status, customer id, tenant code, sync run id, started at, completed at, error message, and created, updated, deleted, and failed counts. Eligibility is a separate in-memory record (whether the tenant can sync, the reason, licensed customer and product ids, and the time). None of this history is durable across process restart.

**Intended design.** A fuller monitoring record could also store batch counts, warnings, an explicit duration field, and a feed for a central management system. Those extra fields are not the current history entry.

At minimum, the intended record would be able to determine:

* When the run started
* When it completed
* Which tenant was processed
* Whether the license was valid
* Number of batches processed
* Number of records processed
* Number of successful records
* Number of failed records
* Warnings
* Errors
* Duration
* Final synchronization status

This information can then be exposed to the local management GUI and, in a cloud deployment, potentially to a central management system.

---

## 13. Management GUI

The management GUI is **not the synchronization engine**.

Its purpose is to provide an administrative interface for the service.

```text
             Management GUI
                    │
                    │ IPC
                    ▼
          Synchronization Service
                    │
                    ▼
               Sync Engine
```

The GUI may provide:

* Service status
* Tenant status
* Last synchronization
* Current synchronization
* Synchronization history
* Errors and warnings
* License status
* Configuration
* Manual synchronization trigger
* Service diagnostics

Closing the GUI must **not stop synchronization**.

---

## 14. Security Model

The service should use multiple security boundaries rather than relying on a single mechanism.

```text
                Tenant Isolation
                       │
              ┌────────┴────────┐
              │                 │
       Application Layer   Database Layer
              │                 │
       Tenant Context      SQL Permissions
              │                 │
              └────────┬────────┘
                       │
                Sync Engine
```

The major security principles are:

1. **Explicit tenant context** (**intended design**, SS-DEC-002; current handlers use `TenantRuntimeAccessor`)
2. **Least-privilege SQL access**
3. **Tenant-specific database connections**
4. **No direct unrestricted database access**
5. **Per-tenant synchronization state**
6. **Per-tenant execution locks**
7. **Isolation of tenant failures**
8. **Secure storage of credentials and configuration**

---

## 15. Service / Sync Engine Boundary

The most important architectural distinction is:

> **Sync scheduling controls when a tenant runs. Worker `ClinicSyncEngine` performs the synchronization run.**

**Current behavior.** `MultiTenantSyncScheduler` and `TenantSyncCoordinator` live in Sync. `ClinicSyncEngine` lives in Worker and is the `ISyncEngine` implementation. The boxes below use those current types. "Sync Engine" in this section means `ClinicSyncEngine`, not a second engine project.

### Synchronization Service

Responsible for:

* **When** synchronization occurs
* **Which tenant** is synchronized
* **Whether** synchronization is allowed
* **How many** tenants can synchronize simultaneously
* **Where** synchronization state is stored
* **How** failures and retries are managed

### Sync Engine (`ClinicSyncEngine`)

Responsible for:

* **What data** is synchronized
* Data validation
* Dependency ordering
* Record processing
* Push/pull behavior
* Conflict handling
* Upsert/delete behavior
* Synchronization-specific business rules

This boundary keeps the service relatively stable even as the synchronization engine evolves.

### Overall Architecture

```text
                    ┌─────────────────────┐
                    │   Management GUI    │
                    └──────────┬──────────┘
                               │ IPC
                               ▼
┌──────────────────────────────────────────────────┐
│             Dentrooper 360 Agent                 │
│                                                  │
│  ┌───────────────┐       ┌───────────────────┐  │
│  │   Scheduler   │──────▶│ Tenant Coordinator│  │
│  └───────────────┘       └─────────┬─────────┘  │
│                                    │            │
│  ┌───────────────┐                 │            │
│  │ License       │─────────────────┤            │
│  │ Validation    │                 │            │
│  └───────────────┘                 ▼            │
│                            ┌─────────────────┐   │
│                            │   Sync Engine   │   │
│                            └────────┬────────┘   │
│                                     │            │
│                            ┌────────▼────────┐   │
│                            │ Tenant Database │   │
│                            └─────────────────┘   │
└──────────────────────────────────────────────────┘
```

---

## 16. Service Algorithm Diagram

The diagram below describes the runtime flow through these components — from installation/provisioning through the repeating tenant selection and batch synchronization loop.

![Dentrooper 360 Agent Service Algorithm](assets/service-algorithm.png)

### Runtime flow summary

1. **Installation / Provisioning** — Install service and configure the Agent.
2. **Detect Deployment Mode** — On-Premise or Cloud.
3. **Provision Tenant Configuration** — One tenant (on-premise) or multiple (cloud).
4. **Provision SQL Access** — Service SQL login/user, required stored procedures, least-privilege `EXECUTE` only, permission verification. Security boundary: tenant-scoped credentials, no direct table access, `CustomerId` on every sync context.
5. **Start Agent Runtime** — Scheduler, Tenant Registry, IPC, Health Monitoring.
6. **Load Eligible Tenants**
7. **Scheduler Selects Tenant Work** — Respects intervals, retries, and concurrency limits.
8. **Acquire Tenant Lock** — **Current behavior:** `TenantSyncCoordinator` calls `BeginRun` on `TenantSyncContext` (customer, tenant code, and run id only) and takes the per-tenant lock. It does not attach `CoreDatabaseContext`.
9. **Validate Tenant License** — **Current behavior:** invalid, unavailable, and other denials skip the tenant. Unavailable denies with `License validation is temporarily unavailable.` It does not grant a grace run.
10. **Open Tenant-Scoped DB Connection** — **Current behavior:** `ClinicSyncEngine` opens the tenant database and publishes it through `TenantRuntimeAccessor` for the run.
11. **Batch Synchronization Loop** — **Current behavior:** `ClinicSyncEngine` runs first sync, non-awaited photo `StartAsync` when first sync is completed, then pull. Acknowledgement runs when pull succeeds and returns changes. Push runs unless pull or acknowledgement stopped the run. **Intended design:** a persistent per-batch cursor that resumes the run after process restart. Run history is not that store.
12. **Finalize SyncRun** — **Current behavior:** the coordinator records the result in `InMemorySyncStatusStore` for this process only. **Intended design:** a durable summary that survives restart.
13. **Post-Run License / Health Validation**
14. **Release Tenant Lock**
15. **Return to Scheduler** — Other tenants continue independently; loop back for next scheduled work.
