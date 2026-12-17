# Backend simplification report

| Field | Value |
| --- | --- |
| Document | Final targeted simplification pass |
| Date | 2026-12-17 |
| Project | `backend-api` only |
| Branch | `refactor/codebase-standrization` |
| HEAD | `481591bc40ffc54b5dfe7150d21fdad660424bf3` (`docs(audit): suspend comprehensive audit and narrow scope to standardization closure`) |
| Structural baseline | Backend product source at `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc`, accepted by `docs/maintenance/standardization-closure-report.md`. Committed backend changes after that commit are audit inventories only. |
| Working tree | Uncommitted. This pass did not commit or push. |
| Cleanup protocol | Not retired. Root documentation, other projects, and the known-issues register were not edited. |

This pass looked for proven-unused code, unnecessary indirection, duplicated logic, and outdated project documentation. It changed only items whose behavioral equivalence could be shown from the current source. Pre-existing defects, packages, schemas, and public wire contracts were left unchanged.

## 1. Completed simplifications

### 1.1 Removed the unused role-seed type

`ProviderRoleDefaults` and its `Seed` array were declared in `Clinic.Domain` and had no C# reference anywhere in the repository. No `nameof`, reflection, configuration, or serializer use was found. `Clinic.Domain` is referenced only by `Clinic.Application` and `Clinic.Infrastructure`.

The roles that are actually stored are seeded by `RoleTableConfiguration.HasData`, using `ProviderRoleIds` and `ProviderRoleNormalizedNames`. Those constants and the four seeded rows are unchanged:

| Id | Name | Normalized name | Sync scope |
| --- | --- | --- | --- |
| `reception` | Reception | `RECEPTION` | `FullClinic` |
| `admit` | Admit | `ADMIT` | `FullClinic` |
| `admin` | Admin | `ADMIN` | `FullClinic` |
| `provider` | Provider | `PROVIDER` | `ProviderPanel` |

The file was renamed from `ProviderRoleDefaults.cs` to `ProviderRoleIds.cs` so the filename matches the remaining primary type. The unused `Clinic.Domain.Enums` import left with the seed type.

B07 had deferred `ProviderRoleDefaults` because it was a public member and non-use was not then treated as sufficient for removal. This pass rechecked the whole repository, the project graph, and the live EF seed. Those checks satisfy the original non-use condition. `ProviderRoleIds` and `ProviderRoleNormalizedNames` remain because they are used.

### 1.2 Corrected the cutover JWT claim statement

`src/Clinic.Application/Security/CUTOVER.md` said every JWT includes `role`, `sync_scope`, and `scope_version`. `JwtTokenService` does not do that.

- `GenerateAccessToken` adds `role`, `sync_scope`, `scope_version`, and `account_id` when an account id is known.
- `WriteCoreToken` and `WriteDeviceToken` do not add `role`, `sync_scope`, or `scope_version`.

The cutover note now states that split. The permission-hook sentence and the `rbac/authRole` UI note were left as written. Authorization behavior was not changed.

### 1.3 Removed empty Sync directories

These directories were left empty by the contract move and contained no files:

- `src/Clinic.Sync/Core/Ack/Records`
- `src/Clinic.Sync/Core/FirstSync/Records`
- `src/Clinic.Sync/Core/PersonPhotos`

Git does not track empty directories, so this removal does not appear in the source diff. The directories are absent from the working tree.

## 2. Deferred candidates

| Candidate | Why it was not changed |
| --- | --- |
| `LoginResponse`, `ApiMetaData`, `GET /api/sync`, `AddApplicationAuth` | Explicitly retained. Public removal still needs a separate compatibility decision. |
| `SyncOperationSource` and `SyncEntityType.ProviderLocation` | Persistence-sensitive enum surface. ISSUE-012 remains deferred. |
| `GuidValidator` name | Responsibility is GUID validation. A rename was previously refused without a responsibility change. |
| `.vscode/settings.json` | Still an empty object. No new evidence that deleting the editor file is safe or useful. |
| Other unused public members | The type scan did not find another unused production type whose removal is both proven and previously authorized. Public contract members stay. |
| Controller `ExecuteAsync` / `ToActionResult` helpers | DEC-008. Auth and sync status-code behavior still differ. |
| Photo-repository ports and audit wiring | DEC-003. Not a simplification of existing behavior. |
| `CorePushStringKeyUpsert.Apply` and `CorePushGuidKeyUpsert.Apply` | One-line forwards to the shared upsert. Inlining them would touch many repositories without a material readability gain. `ApplyRequiringCoreId` has extra behavior and stays. |
| Core and mobile table handlers | Similar shape, different fields and normalization calls. Not equivalent enough to merge. |
| `CUTOVER.md` `rbac/authRole` clause | Not re-verified against mobile UI in this pass. |
| CI SQL comments in `.github/workflows/backend-api.yml` | Outside `backend-api`. ISSUE-008 remains deferred. |
| Payment-test failure, analyzer warning, NuGet advisory, photo SQL test | Pre-existing defects and safety limits. Not fixed. |

## 3. Verification

Commands ran from `backend-api`. SDK `10.0.402`, matching root `global.json`. `PersonPhotoSqlServerWorkflowTests` was not run. No SQL was executed against a Core database.

| Check | Result |
| --- | --- |
| Debug build | `dotnet build Clinic.slnx -c Debug --no-incremental --nologo`. Exit 0. 1 warning, 0 errors. Elapsed 00:00:42.76. |
| Release build | `dotnet build Clinic.slnx -c Release --no-incremental --nologo`. Exit 0. 1 warning, 0 errors. Elapsed 00:00:29.87. |
| Warning identity | `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(174,9)`. Same identity as the accepted filtered baseline. |
| Filtered tests | `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --no-build --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"`. Exit 1. Failed 1, Passed 344, Skipped 1, Total 346, duration 23 s. |
| Failed identity | `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow`. `Assert.NotEmpty()` at line 888. |
| Skipped identity | `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`. |
| NuGet audit | `powershell -NoProfile -File ../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Solution Clinic.slnx -OutputDirectory artifacts/audit`. Exit 1. High `Microsoft.Bcl.Cryptography` 10.0.2, `GHSA-jhxf-6qff-p2jg`, for `Clinic.Api` and `Clinic.Tests`. No other advisory. |

These identities match the filtered B00/B08 baseline and the independent closure review. No new warning, failure, skip, or advisory appeared.

Source diff against HEAD is limited to:

- `backend-api/src/Clinic.Application/Security/CUTOVER.md`
- `backend-api/src/Clinic.Domain/Auth/ProviderRoleDefaults.cs` renamed to `ProviderRoleIds.cs`
- this report

No migration, package, schema, appsettings, solution, or deployment file changed. No file outside `backend-api` was edited by this pass.

## 4. Remaining limitations

- The photo SQL workflow test and the SQL first-sync benchmark were not executed.
- OpenAPI output was not regenerated. This pass did not change contract types or routes.
- Historical assessment, implementation-plan, and implementation-report text still mention `ProviderRoleDefaults` and the old cutover sentence. Those documents record earlier work and were left as historical evidence.
- The empty-directory removal is a working-tree cleanup only.
- Full CI can still run the destructive photo test. This pass did not change workflow files.
- The cleanup protocol remains Active until maintainers retire it. The maintainer retired it on 2026-12-17.
