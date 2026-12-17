# Synchronization Service Architecture

Status: Approved direction — 2026-12-13  
Authority: EP-001–EP-020; SS-DEC-001–015.  
Scope: `sync-service/`. Current implementation evidence: [assessment](../maintenance/codebase-assessment.md), commit `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8`.

## 1. Architecture and ownership

Retain the role-oriented multi-project architecture. Do not introduce a Domain/Application/Infrastructure split or move the concrete engine merely for architectural uniformity.

| Project (prefix Dentrooper360SyncService.) | Responsibility |
|---|---|
| Sync | Scheduling, concurrency, engine abstractions, coordination, status, tenant registry/layout and IPC protocol |
| Worker | Windows Service host/composition, concrete engine, Core SQL, Clinic HTTP, tenant runtime, licensing, logging |
| Management | Administrative operations, configuration and tenant stores, ACLs, DPAPI, service control, IPC client and diagnostics |
| Manager | WinForms administrative UI |
| Wizard | Bootstrapper UI, setup orchestration, SQL provisioning, maintenance and silent setup |
| Installer | MSI packaging and Windows Service registration |
| Bundle | Burn bootstrapper, prerequisites and installation chain |

```mermaid
flowchart TD
 Worker --> Sync
 Management --> Sync
 Manager --> Management
 Wizard --> Sync
 Bundle --> Installer
 Bundle --> Wizard
 Installer -. publish .-> Worker
 Installer -. publish .-> Manager
```

Test projects reference their existing production owners. Solid edges represent project dependencies; dotted edges represent packaging/publishing relationships. Preserve existing dependency direction; no cycles or new cross-product references. Worker and Wizard must not acquire dependencies on Manager. Any new project or significant boundary change requires approval.

## 2. Runtime and tenant ownership

Preserve the existing scheduler, tenant execution lock, license gate, concrete engine and all existing DI registrations/lifetimes. The concrete engine coordinates authentication, first sync, historical photos, pull, acknowledgement and push; preserve actual ordering, failure branches, cancellation, background task semantics and concurrency. Do not generalize direction-specific workflows solely for uniformity.

SS-DEC-002: retain `TenantRuntimeAccessor` and its AsyncLocal scope during cleanup. Explicit tenant execution context is the preferred future direction, subject to a separate lifetime/concurrency and isolation design review. Background photo task lifetime remains an investigation, not a confirmed tenant leak. Do not replace ambient resolution or alter singleton registrations in cleanup.

SS-DEC-011: existing host configuration fallback is retained. Explicit tenant-specific Cloud credentials are the preferred target **subject to verification of the credential issuance and authorization policy**. Document actual behavior separately from intended policy; do not change fallback or assume a shared key is unauthorized without evidence.

## 3. Contract ownership

| Contract | Owner |
|---|---|
| Clinic HTTP request/response DTOs and serialized payloads | Worker, `Clinic/Contracts` (target) |
| HTTP client, auth services and transport execution | Worker, `Clinic` |
| Internal engine models, contexts, handlers, SQL mappings | Worker, `Sync` and relevant implementation folders |
| Scheduler abstractions, status, IPC and shared tenant/layout definitions | Sync, existing ownership |
| Installed configuration and provisioning models | Existing Management/Wizard/Worker owners |

Classify by actual responsibility, not suffix. Mixed transport/execution types may remain if separation requires semantic changes. Do not introduce a new contract assembly, reference backend `Clinic.Contracts`, or merge tenant configuration DTOs across projects during cleanup. Preserve exact wire and disk representations.

## 4. Protected operational boundaries

| Boundary | Preserve |
|---|---|
| Windows Service | Assembly/executable names, service name/account, start and recovery settings |
| MSI/Burn | UpgradeCodes, component identities, product/version sourcing, variables, prerequisites, install layout and published artifacts |
| SQL package | Script contents/order, version, procedure/type lists, names, parameters, result columns, grants, provisioning and outbox semantics |
| ProgramData | Paths, filenames, JSON formats, tenant registry/checkpoints, DPAPI scope and secret formats |
| IPC | Named pipe, operation strings, message format, authorization and access rules |
| Sync | Routes, JSON names, table ordering, batching, retry, idempotency, ack, transaction and failure semantics |
| UI | Manager/Wizard behavior, forms/resources, installation flow and prompts |

Keep .NET 10 managed targets (including existing Windows-specific TFMs), SDK pin, package versions and WiX toolchain unchanged. The backend's separate .NET 9 constraint does not apply to this service. No installer/SQL execution or machine-state modification is authorized by cleanup.

## 5. Security and future architecture

Retain separate SID/ACL implementations for now (SS-DEC-005). Shared SID derivation is a candidate for future consolidation, but permission policies must remain resource-specific. No shared Windows library is authorized now. Preserve licensing algorithms, tenant configuration, SQL transport security and logging behavior; report defects separately. Vulnerability remediation is a separately planned high-priority task, not part of structural cleanup.

## 6. Verification

Verify managed project dependencies, exact runtime and packaging identities, serialization, DI, reflection/resource discovery and external consumer compatibility. Managed builds alone do not establish installer compatibility. Establish MSI and Bundle compile baselines when tooling is available and safe, without installation. Follow the [cleanup plan](../maintenance/cleanup-plan.md).
