# Backend Project Structure

Status: Approved ownership rules; illustrative directory names subject to inventory.  
Scope: `backend-api/`

## 1. Top-level structure

```text
backend-api/
  AGENTS.md
  .editorconfig
  Clinic.slnx
  deploy/
  docs/engineering/
  docs/maintenance/
  src/
    Clinic.Api/
    Clinic.Application/
    Clinic.Contracts/
    Clinic.Domain/
    Clinic.Infrastructure/
    Clinic.Sync/
  tests/Clinic.Tests/
```

Retain existing solution/project names, deployment layout and one test project. Do not create directories without actual content.

## 2. Ownership-based organization

| Project | Organization |
|---|---|
| Api | Controllers, Security, host composition and configuration; no business logic relocation into HTTP |
| Application | Security module grouped by responsibility; shared Normalization and Validation as justified |
| Contracts | Common, Auth, Sync; protocol families below Sync |
| Domain | Existing shared enums, interfaces and constants |
| Infrastructure | Persistence/{Models,Configurations,Migrations}, Repositories/{Auth,Sync}, external adapters |
| Sync | Common, Core and Mobile; operation then table/role as established |
| Tests | Feature and verification purpose; keep shared fixtures separate; move helper tests out of Contracts only where appropriate |

## 3. Target contract layout (DEC-002)

```text
Clinic.Contracts/
  Common/
  Auth/
  Sync/
    Common/
    Core/
      Push/
      Pull/
      Ack/
      FirstSync/
      PersonPhotos/
    Mobile/
      Push/
      Pull/
      Photos/
```

Use table-specific folders inside operation groups when enough related wire types exist. Shared transport DTOs used by multiple directions belong at their narrowest common ownership scope; do not duplicate types or change shape to force symmetry. Exact names depend on the contract inventory. Keep internal `Records`, `Context`, `Tables`, `Orchestration`, `Validation` and repository ports in Clinic.Sync; retain existing folder terminology where meaningful. Do not create empty folder skeletons.

## 4. Security target (DEC-004)

```text
Clinic.Application/
  Security/
    Authentication/
    Authorization/
    Sessions/
    Tokens/
    Pairing/
    Clinics/
    Crypto/
    Audit/
    Options/
    DependencyInjection.cs
  Normalization/
  Validation/
```

This is an ownership map, not a requirement to instantiate each folder. Map actual types to the narrowest responsible submodule; keep shared security-specific abstractions in an appropriate security scope. Preserve DI aliases, service implementations and lifetimes. Retain compatibility shims where required; do not remove them automatically.

## 5. File rules

Match primary type names and namespaces to folders; separate public interfaces by default. Cohesive private/nested helpers may remain together. Do not move generated artifacts, migration files or deployment paths. Internal CLR names may change only where approved and verified; wire names and persisted identifiers remain unchanged.

See [Architecture](architecture.md) and [Coding Standards](coding-standards.md).
