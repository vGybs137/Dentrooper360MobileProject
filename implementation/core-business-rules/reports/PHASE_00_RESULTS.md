# Phase 0 results

| Field | Value |
| --- | --- |
| Date | 2026-12-29 |
| Branch | `main` |
| Commit | `6df877c74003718097d11a46319521c45e18cf98` |
| Working tree at start | Clean, tracking `origin/main` |
| Functional implementation | Not started |
| Existing project docs modified | No |

## Findings

The recent authentication refactor changed several briefing findings. Clinical mobile endpoints already require a device JWT **and** `X-Provider-Session`. Pairing alone cannot sync clinical data. Logout of the clinical session already exists, including offline pending-logout revocation.

The remaining identity defect is still real: login authenticates `Provider`, not `TB_Operateur`. Two operators sharing a provider cannot be represented. Clinical sessions bind `ProviderId`. Local databases are per clinic, not per operator.

Authorization is still stubbed. `IsPermissionAllowed` allows any authenticated principal. Live mobile pull always applies `FullClinic`. Four generic global roles remain. Core `TB_ROLES` / `TB_Object_Roles` are not synchronized.

Core apply still stamps user `-1` and only writes persons, patients and appointments. Payments, recalls and services are Core-to-cloud only. Payment first-sync drops negative amounts and omits advances. Payments are cached on the phone.

Existing safeguards to preserve: dual JWT key isolation, persisted sessions, refresh rotation and reuse detection, pairing, SecureStore vaults, `sessionEpoch` / provider `generation` guards, pending logout, SQLCipher with no plaintext fallback, tenant-scoped queries, outbox claim/ack, and apply `SourceID` idempotency.

## Task reconciliation

| Set | Count | Notes |
| --- | --- | --- |
| Original tasks | 39 | All reconciled. None verified. |
| Supplementary tasks | 8 | All retained. See [DECISIONS.md](../DECISIONS.md) D-06. |
| Finalized tasks | 47 | |

Status summary:

- Not Implemented: 32
- Partially Implemented: 14
- Blocked: 1 (`P5-01`, missing Core `DayName` evidence)
- Implemented — Unverified: 0
- Implemented — Verified: 0

P1-03 and P1-04 are Partially Implemented because dual-session clinical auth and provider audit stamping already exist, while operator identity does not.

## Implementation order

See [MASTER_PLAN.md](../MASTER_PLAN.md). First task: **P1-01**.

## Baseline verification

Environment: Windows, .NET SDK 10.0.402 (global.json pin), Node 24.22.1, npm 11.19.1.

| Command | Result |
| --- | --- |
| `dotnet build Clinic.slnx -c Debug` | **Failed**. Output files locked by running `Clinic.Api` (PID 27652). Restore also hit a transient NuGet download interruption, then continued. |
| `dotnet build Clinic.slnx -c Release` | **Passed**. 0 warnings, 0 errors. |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Release` | **Failed**: 375 passed, 1 failed, 8 skipped, 384 total. Failure: `CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` (`Assert.NotEmpty` on error codes). Pre-existing ISSUE-001 / ISSUE-014. Skipped: SQL Server auth integration (7) and first-sync benchmark (1); opt-in unset. |
| `npm run check` in `mobile-app/` | **Passed**. typecheck, lint:ci, architecture, naming, responsibilities, baseline integrity, validation tests (69), hardening tests, i18n. |
| `npm run audit:ci` | **Failed**. Proposed/unapproved npm exceptions, unexempted `domutils` and `node-forge` advisories, severity increase on `css-select`, obsolete `plist` exception. Related to ISSUE-032. Not fixed in Phase 0. |
| Sync Worker tests Release | **Passed**: 237 passed, 0 failed, 0 skipped. NU1902/NU1903 on `System.Security.Cryptography.Pkcs` 9.0.11. The unfiltered suite includes `PersonPhotoSqlServerWorkflowTests`, which creates local database `Dentrooper360_Core_PhotoTest` (ISSUE-017). No operational Core database was targeted. Future runs should exclude that test unless isolated resources and authorization exist. |
| Sync orchestrator tests | **Passed**: 15/15 |
| Sync management tests | **Passed**: 24/24 |
| Wizard tests `--filter Category!=Integration` | **Passed**: 159/159. Lifecycle integration tests excluded (ProgramData writes, ISSUE-018). |
| Manager Release build | **Passed**. 0 warnings, 0 errors. |
| Backend NuGet audit | **Failed** (exit 1). High `Microsoft.Bcl.Cryptography` 10.0.2 (GHSA-jhxf-6qff-p2jg) on Api and Tests. |
| Sync-service NuGet audit | **Failed** (exit 1). High and Moderate `System.Security.Cryptography.Pkcs` 9.0.11. |
| MSI/Bundle compile | **Not run**. Installer workflow is `workflow_dispatch` only; Phase 0 did not package installers. |
| Native Android/iOS builds | **Not run**. Outside CI. |
| Core SQL / stored procedures | **Not executed**. Permanent agent prohibition. |

## Known architectural violations (baseline, not fixed)

- Photo repositories injected into `SyncController` (DEC-003 grandfathered).
- Permission stub ISSUE-013.
- Designer-less migrations ISSUE-011.
- Core pull limited to persons/patients/appointments while mobile push enqueues more entity types.
- Destructive sync tests not actually gated (ISSUE-017/018/048).
- Deferred known issues remain deferred; Phase 0 did not remediate them.

## Critical blockers

1. Core desktop source, Core SQL reference and original test matrix unavailable.
2. Desktop procedures called by apply scripts are not in this repository.
3. `P5-01` blocked until maintainer-supplied `DayName` and desktop scheduling-argument evidence.
4. Agents cannot execute Core SQL; Phase 4/5/8 runtime proof requires maintainer execution.
5. Destructive development resets require explicit authorization.
6. 5–10 second security propagation cannot be met by the current 2-minute / 5-minute intervals.

## Recommended first implementation task

**P1-01** — Separate login accounts, providers and roles for each clinic.

Specification: [../phases/phase-01/P1-01.md](../phases/phase-01/P1-01.md)

Ready for review. Phase 1 must not start until the maintainer approves.

## Phase 0 completion

Phase 0 completion requirements are met for documentation, reconciliation, baseline recording and first-task identification. Approval is requested before any functional implementation.
