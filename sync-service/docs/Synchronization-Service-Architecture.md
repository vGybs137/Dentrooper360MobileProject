# Dentrooper 360 Synchronization Service Architecture

## 1. Service Overview

The **Dentrooper 360 Synchronization Service** is a Windows background service responsible for executing and managing synchronization between the **Dentrooper 360 mobile database** and the **Core Clinic System**.

The service operates independently of the local management interface and is designed to support two deployment models:

* **On-Premise Deployment** — the service is installed within a clinic environment and manages synchronization for a single tenant.
* **Cloud Deployment** — a service instance can manage synchronization for multiple tenants concurrently.

The service is responsible for **when and where synchronization runs**, while the existing **Sync Engine** remains responsible for the actual synchronization logic and data processing.

This separation allows the synchronization engine to remain reusable while the service provides the operational infrastructure required to run it reliably in production.

---

## 2. Responsibilities

| Responsibility                    | Description                                                                                                                               |
| --------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| **Installation & Provisioning**   | Configures the service and provisions the database access required by the service.                                                        |
| **Tenant Management**             | Maintains the configuration and execution context of each tenant.                                                                         |
| **Scheduling**                    | Determines when synchronization should be executed.                                                                                       |
| **License Validation**            | Verifies that a tenant is licensed before synchronization begins.                                                                         |
| **Database Access**               | Establishes tenant-specific connections using restricted database credentials.                                                            |
| **Synchronization Orchestration** | Invokes the Sync Engine and controls the synchronization lifecycle.                                                                       |
| **Batch Processing**              | Processes large synchronization workloads in bounded batches rather than a single large payload.                                          |
| **Concurrency Control**           | Allows multiple tenants to synchronize concurrently while preventing conflicting synchronization runs for the same tenant.                |
| **Failure Isolation**             | Ensures that a failure affecting one tenant does not terminate synchronization for other tenants.                                         |
| **Recovery**                      | Maintains synchronization state required to resume interrupted operations.                                                                |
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

An on-premise installation is associated with a **single tenant**. The service communicates with the clinic's Core database and performs synchronization according to the configured schedule.

Although only one tenant is normally present, the service should still use the same tenant-aware architecture as the cloud deployment. This prevents the on-premise implementation from becoming a special-case implementation.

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

Every synchronization execution must have an explicit tenant context.

Conceptually:

```text
TenantSyncContext
├── CustomerId
├── TenantCode
├── SyncRunId
└── CoreDatabaseContext
```

Synchronization code should never rely on a global or implicit `CurrentTenant`.

Instead, tenant information should be passed explicitly through the synchronization workflow.

This prevents accidental cross-tenant operations and makes the synchronization pipeline easier to reason about and test.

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

An invalid license prevents the synchronization run from proceeding.

The service should distinguish between:

* **License is invalid**
* **License validation failed because the licensing system is temporarily unavailable**

These are not necessarily the same condition.

A production implementation may therefore maintain a controlled cached license state or grace period rather than treating every network failure as an immediately invalid license.

---

## 9. Batch Synchronization

After the tenant passes validation, the service creates a synchronization execution context and invokes the existing Sync Engine.

The service itself acts as the **orchestrator**, while the Sync Engine performs the actual synchronization work.

Conceptually:

```text
Synchronization Service
        │
        ▼
TenantSyncCoordinator
        │
        ▼
Sync Engine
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

Each batch should have sufficient metadata to identify its position within the synchronization run.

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

Synchronization should not depend on the service remaining alive for the entire operation.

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

After restarting, the service should be able to determine the state of the previous synchronization run and continue from the appropriate point where the synchronization design permits it.

Persistent synchronization state is therefore preferable to keeping the entire execution state only in memory.

This is particularly important for cloud deployments where multiple tenants may have long-running synchronization operations.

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

Every synchronization run should produce a structured result.

At minimum, the service should be able to determine:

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

1. **Explicit tenant context**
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

> **The service controls synchronization execution; the Sync Engine controls synchronization behavior.**

### Synchronization Service

Responsible for:

* **When** synchronization occurs
* **Which tenant** is synchronized
* **Whether** synchronization is allowed
* **How many** tenants can synchronize simultaneously
* **Where** synchronization state is stored
* **How** failures and retries are managed

### Sync Engine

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
8. **Acquire Tenant Lock** — Create `SyncRun` and `TenantSyncContext`.
9. **Validate Tenant License** — Invalid → skip SyncRun, release lock, continue other tenants.
10. **Open Tenant-Scoped DB Connection** — Verify connectivity and permissions.
11. **Batch Synchronization Loop** — Request → Validate → Process → Commit → Persist Cursor → Record Result. Recovery boundary: persistent SyncRun/batch state, retry failed batches, safe resume after restart.
12. **Finalize SyncRun** — Persist summary, errors, and metrics.
13. **Post-Run License / Health Validation**
14. **Release Tenant Lock**
15. **Return to Scheduler** — Other tenants continue independently; loop back for next scheduled work.
