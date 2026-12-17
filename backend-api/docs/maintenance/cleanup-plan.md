# Backend Structural Cleanup Plan

Status: Historical. Implementation is complete. The parent protocol is pending retirement, not Retired, until the maintainer accepts [final closure](../../../docs/maintenance/final-closure-report.md). The decisions below are preserved. This plan does not authorize a new cleanup pass.  
Baseline: [Assessment](codebase-assessment.md), assessed commit `c505aba451167b10153895d16a87e48b7c06ffef`.  
Parent protocol: [Repository cleanup](../../../docs/maintenance/cleanup-plan.md).

## 1. Maintainer decision register — 2026-12-13

| ID | Disposition |
|---|---|
| DEC-001 | Retain thin Domain and Infrastructure persistence models. |
| DEC-002 | Option B: centralize public transport contracts during cleanup, conditional on dependency and compatibility verification; defer blocked groups. |
| DEC-003 | Target dependency inversion for API photo repositories; defer implementation and audit wiring review. |
| DEC-004 | Consolidate Application Auth and Security under Security, preserving behavior. |
| DEC-005 | Allow only proven-safe unused-code removal. |
| DEC-006 | Retain Core push registry-driven assembly scanning and other explicit registrations. |
| DEC-007 | Seal safe implementations; preserve existing public contracts and inheritance. |
| DEC-008 | Defer controller helper consolidation. |
| DEC-009 | Rename redundant first-sync internal types after compatibility checks. |
| DEC-010 | Separate NuGet vulnerability remediation planning authorized; no dependency changes in cleanup. |
| DEC-011 | .NET 10 migration rejected due to server runtime constraint; keep net9.0. No framework migration task. |
| DEC-012 | Adopt approved backend coding conventions. |

## 2. Baseline and review qualifications

Agent-reported baseline: Debug/Release builds passed, one xUnit2031 warning; 345 passed, 1 failed (`Payment_MissingRequiredCurrency_SkipsTheRow`), 1 skipped (SQL benchmark), 347 total; High NuGet advisory GHSA-jhxf-6qff-p2jg reported for transitive Microsoft.Bcl.Cryptography 10.0.2. Independent review verified representative source findings and documentation-only commit diff, not execution. Re-establish safe comparable baseline on current HEAD before changes.

`LoginResponse` inherits `AuthSessionResponse`; do not seal the base or remove public DTOs. `SyncEntityType.ProviderLocation` uses implicit numeric enum values; retain all members. `PersonPhotoSqlServerWorkflowTests` recreates a local database; verify isolation before running. The reported framework support risk remains a deployment constraint, not authorization for migration. Keep assessment as historical evidence; update known issues rather than silently correcting historical findings.

## 3. Execution batches

| Batch | Scope | Exit gate |
|---|---|---|
| B00 | Read instructions; inventory HEAD, build/test baseline and safe SQL environment; record actual commands | Baseline documented; no source changes |
| B01 | Documentation alignment; qualify obsolete Security/CI descriptions, without changing workflow behavior (REC-002) | Documentation matches current implementation |
| B02 | Formatting, redundant imports, banners, interface files, file names and test folder placement (REC-005/006/007/012) | Focused diff, compile and relevant safe tests |
| B03 | Encapsulation and safe implementation sealing (REC-003/004) | Inheritance, consumer, reflection and serializer checks; no public contract sealing |
| B04 | First-sync names (REC-008) | CoreFirstSyncContext, CoreFirstSyncOrchestrator, ICoreFirstSyncOrchestrator; DI and reference verification |
| B05 | Security module regrouping (REC-009) | File-level map approved or covered by scoped task; same registrations, configuration, auth behavior |
| B06 | DEC-002 transport contract relocation | Inventory and dependency gate below; independently reviewable contract family batches |
| B07 | Proven-safe unused artifacts (REC-001) | Evidence of non-use; retain uncertain/public/persistence-sensitive items |
| B08 | Final cross-layer verification and documentation | No new known regressions; report limitations and remaining issues |

Do not implement REC-010 or REC-011. Preserve public GET /api/sync, LoginResponse, ApiMetaData and enum members. Public AddApplicationAuth removal requires explicit separate compatibility approval. Do not rename GuidValidator solely because its name differs from a normalizer: verify responsibility first.

## 4. B06 contract migration gate

Before editing, produce a type inventory including source path, destination, external endpoint/protocol reachability, nested/generic/base dependencies, current CLR and wire identities, serializer attributes, validators, registry/reflection usages, DI, tests and consumers. Inspect both mobile-app and sync-service for integration references only; no changes to those projects. Classify each type: move, retain, shared transport, or blocked/defer. Review dependency closure and proposed direct project references; no implementation dependency from Contracts, no cycles, no new packages. Preserve existing contract project independence where possible.

For each coherent protocol family, capture relevant pre-change JSON fixtures or existing contract-test evidence and OpenAPI schema/operation comparison where available. Move only pure transport types and necessary transport abstractions, update imports/references, and preserve wire names, attributes, nullability, enum encodings, defaults, validation, status codes, error codes, WatermelonDB shapes, table ordering and algorithms. Do not introduce new mapping layers, type forwarders or compatibility shims without separate review. Verify external CLR consumers, assembly-qualified name use, schema IDs, source generation, generic DI and registry lookup. Stop and defer when evidence is insufficient. A successful build is necessary but not sufficient.

## 5. Verification commands and safety

Run from backend-api when safe: `dotnet build Clinic.slnx -c Debug`, `dotnet build Clinic.slnx -c Release`, `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo` (only after verifying database isolation), and existing `.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1` with its documented CI arguments when applicable. Inspect CI first for exact commands. If the SQL environment is unverified, use a documented test filter excluding the destructive photo workflow class and other unsafe tests; compare against the same filtered baseline. Do not change tests or suppress failures. Report identities of failures/skips/warnings and environment limitations; no production resources.

## 6. Exit and retirement

No behavior, wire, schema, dependency-package or deployment changes; no new known verification failures; approved ownership and organization applied or blocked groups documented. Maintainer reviews and approves completion. Keep this decision register as historical evidence. When the entire ecosystem cleanup ends, retire the root and project cleanup plans and remove cleanup-specific references/sections from root and backend AGENTS.md and any other active agent instructions. Preserve permanent standards and known-issues register. Do not retire the root protocol at backend-only completion.
