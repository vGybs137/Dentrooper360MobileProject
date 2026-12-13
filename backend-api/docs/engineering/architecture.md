# Backend Architecture

Status: Approved engineering direction — 2026-12-13  
Scope: `backend-api/`  
Authority: [Repository engineering principles](../../../docs/engineering/principles.md)

## 1. Architecture and ownership

Retain the pragmatic layered architecture. Do not introduce a rich domain model, mediator framework, microservices or additional layers solely for consistency.

| Project | Responsibility |
|---|---|
| Clinic.Api | HTTP endpoints, transport adaptation, authentication/authorization integration, host composition |
| Clinic.Application | Application use cases, security module, application-owned ports and validation |
| Clinic.Contracts | Public transport DTOs, protocol records, serialization contracts and shared response envelopes |
| Clinic.Domain | Lightweight shared kernel: enums, domain constants and entity abstractions; no persistence dependency |
| Clinic.Sync | Sync orchestration, handlers, validators, execution state, registries, repository ports |
| Clinic.Infrastructure | EF Core models, configurations, migrations, repository implementations, external I/O |
| Clinic.Tests | Unit, integration, contract and performance verification |

## 2. Dependency rules

Arrows denote dependencies, not data flow. The following is the approved direction, based on the assessed references plus DEC-002.

```mermaid
flowchart TD
  Api[Clinic.Api] --> App[Clinic.Application]
  Api --> Contracts[Clinic.Contracts]
  Api --> Sync[Clinic.Sync]
  Api --> Infra[Clinic.Infrastructure]
  App --> Domain[Clinic.Domain]
  App --> Contracts
  Sync --> App
  Sync --> Contracts
  Infra --> Domain
  Infra --> App
  Infra --> Sync
  Infra -. when directly needed .-> Contracts
  Tests[Clinic.Tests] --> Api
  Tests --> Infra
  Tests --> Sync
```

- Domain and Contracts remain independent of implementation projects. Do not add Domain or other project dependencies to Contracts without a separately reviewed justification; keep the existing dependency-free contract project where possible.
- Add direct references where needed for relocated contract types rather than relying on incidental transitive access. No circular references.
- Api may reference Infrastructure for composition. Endpoint logic should depend on application/sync ports or meaningful use-case services, not concrete persistence repositories. Existing photo repository dependencies and audit decorator wiring are grandfathered during cleanup (DEC-003); do not redesign them.
- Ports belong with their consumers. Infrastructure implements ports; it does not own application policy.
- Keep EF persistence entities in Infrastructure (DEC-001). Introduce domain entities only for justified future requirements.

## 3. Contract ownership (DEC-002)

All externally exposed backend transport contracts belong in `Clinic.Contracts`, including Core and mobile sync requests, responses and nested wire DTOs. Internal execution records, contexts, state, accumulators, table registries, repository ports and validators stay with the processing module. Classify by actual role and reachability from a wire contract, not suffix or visibility alone.

Relocation is authorized only after a dependency and compatibility inventory. Preserve JSON names, attributes, converters, defaults, nullability, validation, protocol semantics, status codes, routes, errors, OpenAPI schema behavior, and externally consumed CLR identity. Check reflection, DI, type-keyed registries and consumers across the monorepo. Do not move behavioral code into Contracts to eliminate a dependency; stop and defer any blocked group. Avoid introducing new mapping layers or duplicate DTOs merely to make relocation possible.

## 4. Security organization (DEC-004)

`Clinic.Application.Security` is the canonical application module for authentication, sessions, authorization, pairing, clinic membership, tokens, crypto and auditing. Group services, ports and supporting types by actual responsibility. Keep unrelated normalization and general validation separate. Preserve existing authentication behavior, service lifetimes, registrations, options keys, serialized contracts and tenant/provider scope. Do not move Infrastructure implementations into Application.

## 5. Dependency injection (DEC-006)

Explicit registration is the default. Preserve Core push's registry-driven, narrowly scoped repository assembly discovery and fail-fast missing/ambiguous implementation checks. Preserve manual registrations elsewhere and service lifetimes, ordering, aliases and decoration behavior. New scanning mechanisms require justification and approval.

## 6. Compatibility and operational constraints

- Maintain `net9.0`, root SDK pin and existing deployment/hosting configuration. The server runtime constraint is binding; .NET 10 migration is not authorized (DEC-011). Record support risk as a constraint without assigning a migration task.
- Preserve database schema, migrations, EF mapping, persisted enum values, transaction boundaries, query behavior and synchronization ordering, idempotency and conflict semantics.
- Retain separate controller response handling until a dedicated policy is approved (DEC-008).
- Preserve tenant/provider authorization and filtering, secret management and audit behavior. Do not expose sensitive data.
- Existing architectural exceptions are recorded, not precedent for new code. Escalate deviations from approved boundaries.

## 7. References

- [Microsoft architectural principles](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/architectural-principles)
- [Microsoft dependency injection guidelines](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection-guidelines)
- [Assessment baseline](../maintenance/codebase-assessment.md)
- [Decision register and cleanup execution](../maintenance/cleanup-plan.md) (historical approval record when retired)
