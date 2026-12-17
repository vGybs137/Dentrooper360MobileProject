# Synchronization Service Simplification Report

| Field | Value |
| --- | --- |
| Document | Final simplification pass for `sync-service` |
| Date | 2026-12-17 |
| Scope | `sync-service` only. Root documentation, other projects, and audit registers were not edited. |
| Baseline | Accepted structural tree from the standardization closure: combined Wizard moves in `3497d55` and the remaining sync standardization in `e93c9e6`. Safe verification identity is the closure review on `19c99ea`: Release build with 8 package warnings, and 357 filtered tests passed. |
| Cleanup protocol | Not retired. Deferred decisions SS-DEC-002, SS-DEC-005, and SS-DEC-011 stay in force. |

## Completed simplifications

Unused `using` and `global using` directives were removed from 89 C# files (271 lines). The compiler diagnostic IDE0005 selected them. Every C# hunk is a deletion of an import. No type, method, attribute, SQL text, project file, or package reference changed.

The imports were leftovers from file splits. Wizard maintenance and connection files carried `System.Text.Json`, `WixToolset.BootstrapperApplicationApi`, `System.Data.Odbc`, `System.Text.RegularExpressions`, and `Microsoft.Win32` on types that do not use those namespaces. `Program.cs` dropped `Microsoft.Extensions.Hosting.WindowsServices` because `AddWindowsService` is already in scope through the Worker SDK usings. Two Wizard `GlobalUsings.cs` files dropped namespaces that no remaining file uses.

The closure addendum in `implementation-report.md` quoted the frontend commit message as `refactor(frontend): complete mobile codebase standardization`. The committed message is `refactor(frontend): complete codebase standardization and structural cleanup`. That sentence was corrected. The path table was already right.

`.editorconfig` was not left with a new diagnostic severity. The IDE0005 severity used to find the imports was removed after the edit.

## Deferred candidates

| Candidate | Why it stays |
| --- | --- |
| `IClientLicenseValidator` | Public interface. The only reference is `ClientLicenseValidator`'s base list. SS-B07 kept it. Removing it would change the public surface of the service executable. |
| `SyncScheduler`, `CoreDatabase(IConfiguration)`, `NoOpSyncEngine`, `AllowAllTenantSyncEligibility`, `NoOpPersonPhotoSyncOrchestrator` | Tests construct them. Coding standards treat test-only code as live. |
| Ambient tenant runtime (SS-DEC-002) | Explicit tenant context still needs a lifetime and isolation review. |
| Wizard and Management SID/ACL helpers (SS-DEC-005) | The helpers are related, not proven equivalent. Permission policy stays resource-specific. |
| Host `Clinic:ApiKey` fallback (SS-DEC-011) | Current behavior is intentional until credential policy is decided. |
| Per-type `JsonSerializerOptions` | Disk and wire formats are owned separately. Merging them was not shown to be behavior-preserving. |
| `LifecycleIntegrationTests` empty-tenant assertion (ISSUE-047) | The product registers one Cloud tenant. Changing the assertion or `EnsureRegistered` is a test or behavior change, not an unused-code removal. |
| CI opt-in comments (ISSUE-048) | The workflow is outside `sync-service`. This pass does not edit it and does not suppress tests. |
| Historical assessment, cleanup plan, and `docs/audit/feature-inventory.md` | They still describe `UserLicenseActivation` and the nested installer workflow as present. Those files are historical or audit records and were not rewritten. |

No unused production type was found beyond the interface above. Private test hooks (`ResetForTests`, `ApplyAccess`, Wizard page test methods) are called from the test projects.

## Verification

Commands were run from `sync-service` on 2026-12-17. SDK `10.0.402`. `PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` were not run. No SQL was executed. Installers were not built or installed. The Windows service was not registered.

| Command | Result | Versus accepted baseline |
| --- | --- | --- |
| `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` | Exit 0. 0 errors. 8 warnings, all NU1902 and NU1903 for `System.Security.Cryptography.Pkcs` 9.0.11 (GHSA-2fmv-rv2c-59x7, GHSA-846f-f764-76mx) on Worker and Worker tests. | Same warning identity and count. |
| Worker tests, `FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests` | Passed 162, Failed 0, Total 162. | Same counts. |
| Sync tests | Passed 15, Failed 0, Total 15. | Same counts. |
| Wizard tests, `FullyQualifiedName!~LifecycleIntegrationTests` | Passed 159, Failed 0, Total 159. | Same counts. |
| Management tests | Passed 21, Failed 0, Total 21. | Same counts. |

Safe total: 357 passed, 0 failed.

## Remaining limitations

- Full CI is still unfiltered and can run the destructive photo and lifecycle tests. This pass does not change that.
- Install, upgrade, MSI compile, and bundle compile were not repeated.
- Package advisories remain. Dependencies were not upgraded.
- Public contracts, SQL scripts, WiX sources, service identity, IPC names, and sync ordering are unchanged.
- The cleanup protocol stays Active. The maintainer retired it on 2026-12-17.
