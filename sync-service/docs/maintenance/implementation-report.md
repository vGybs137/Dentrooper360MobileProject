# Synchronization Service Structural Standardization — Implementation Report

SS-B08 final verification, recorded on 2026-12-17. This report covers batches SS-B00 through SS-B08. It does not retire the cleanup protocol.

Commands in the final verification section were run from `sync-service` on 2026-12-17. SDK `dotnet --version` exited 0 and printed `10.0.402`. Current HEAD is `4a0e7d3a8a49087fafd01791fc3cc04519b993b4`. The SS-B00 baseline was captured at `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc` before these source edits. Commits after that SHA did not change synchronization-service application source. The structural edits remain in the working tree.

## Completed batches and structural changes

| Batch | Outcome |
| --- | --- |
| SS-B00 | Baseline recorded. No application source was edited. |
| SS-B01 | Architecture, tenant-registry, and lifecycle-test documentation aligned with current behavior. Host `Clinic:ApiKey` fallback was documented and not changed. |
| SS-B02 | Person-photo interfaces and the no-op orchestrator, plus ack and pull result types, were split into their own files. Namespaces and signatures were kept. |
| SS-B03 | 42 test classes were sealed (25 Worker, 3 Sync, 14 Wizard). Four production members became private: `WindowsInstallationInspection.ServiceRunningTimeout`, `CoreAuthSessionService.AccessTokenSkew`, `CoreAuthSessionService.ProactiveRefreshInterval`, and `CoreFirstSyncRequestBatch.EnvelopeBytes`. |
| SS-B04 | Renamed `ClinicPullSyncEngine` to `ClinicSyncEngine`, `CoreFirstSyncSyncOrchestrator` to `CoreFirstSyncOrchestrator`, `ICoreFirstSyncSyncOrchestrator` to `ICoreFirstSyncOrchestrator`, `CoreFirstSyncSyncResult` to `CoreFirstSyncResult`, and person-photo `Start` to `StartAsync`. |
| SS-B05 | Handwritten Worker namespaces gained `.Worker`. `Program.cs` stayed top-level statements. The development log category became `Dentrooper360SyncService.Worker.Licensing`. |
| SS-B06 | 25 Wizard UI files moved under `Presentation/`. Folder namespaces replaced flattened Wizard namespaces. Both Wizard `GlobalUsings.cs` files were updated. `sql/` stayed in place. |
| SS-B07 | 22 HTTP models moved under Worker `Clinic/Contracts` with 0 type-body differences. `UserLicenseActivation` was removed. Both `CreateDefault` methods were removed. Nested `sync-service/.github/workflows/installer.yml` was removed. |
| SS-B08 | Full diff inspection and a fresh SS-B00 command set. This report. No further structural change. |

No regression introduced by SS-B01 through SS-B07 required a correction.

## Final architecture and project organization

Ownership stays as approved:

- **Sync** (`Dentrooper360SyncService.Sync`): scheduling, coordination, engine abstractions, status, registry, and the IPC protocol constants.
- **Worker** (project `Dentrooper360SyncService.Worker`, assembly `Dentrooper360SyncService`): Windows service host, Clinic HTTP client, SQL sync execution, licensing, configuration, and logging. Handwritten namespaces are `Dentrooper360SyncService.Worker` plus the folder segments. `Program.cs` has no namespace.
- **Management**: administrative operations and installed-configuration access for the local GUI.
- **Manager**: management UI. It references Management, which references Sync.
- **Wizard**: setup, validation, provisioning, and silent install. UI lives under `Presentation/`. SQL packages stay in `src/Dentrooper360SyncService.Wizard/sql` (56 files).
- **Installer and Bundle**: WiX packaging projects. They are compiled separately from `Dentrooper360SyncService.slnx`.

The managed solution builds Sync, Worker, Management, Manager, Wizard, and the four test projects. Worker references only `Dentrooper360SyncService.Sync`. There is no backend project reference and no new assembly. HTTP transport contracts live in Worker `Clinic/Contracts`. `ClinicHttpResult<T>` stays in `Clinic/ClinicApiModels.cs` with the Clinic client types. IPC and installed-configuration contracts stay with their existing owners.

Target frameworks are unchanged: Worker, Sync, and their tests are `net10.0`; Wizard, Management, Manager, and their tests are `net10.0-windows`. Package versions were not changed. WiX source was not edited.

## Namespace and contract relocation

Worker namespaces now include `.Worker`. The development logging filter in `appsettings.Development.json` follows that namespace. `ILogger<T>` category text changes with the namespace and type renames. That consequence was accepted for SS-B05 and SS-B04. Message text and the rolling-file format were not changed. Sync-project namespaces were not given a `.Worker` prefix.

Wizard UI namespaces are `Dentrooper360SyncService.Wizard.Presentation.Forms`, `.Pages`, and `.Session`. Other Wizard folders keep their segment (`Application.Session`, `Connection.Browse`, `Connection.Odbc`, `Connection.Test`, `Maintenance.*`, `Provisioning.*`, `Silent.Password`, `Silent.Policy`, `Validation.*`). `Program.cs` stays `Dentrooper360SyncService.Wizard`.

The 22 moved HTTP types, one public type per file, are:

| Family | Namespace |
| --- | --- |
| Common | `Dentrooper360SyncService.Worker.Clinic.Contracts.Common` |
| Auth | `Dentrooper360SyncService.Worker.Clinic.Contracts.Auth` |
| Pull | `Dentrooper360SyncService.Worker.Clinic.Contracts.Pull` |
| Push | `Dentrooper360SyncService.Worker.Clinic.Contracts.Push` |
| FirstSync | `Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync` |
| PersonPhotos | `Dentrooper360SyncService.Worker.Clinic.Contracts.PersonPhotos` |
| Ack | `Dentrooper360SyncService.Worker.Clinic.Contracts.Ack` |

SS-B08 compared each new contract file body, ignoring usings and namespace declarations, with the pre-move source at HEAD. All 22 bodies were present. Body differences: 0. Wire names, defaults, attributes, nullability, and mutability were not changed.

Renamed production and test files for the engine and first-sync orchestrator match HEAD after reversing the approved type and `StartAsync` names and ignoring namespace lines. `ClinicSyncEngine` still discards the photo task.

## Diff inspection

The working-tree diff against HEAD was inspected for behavior, contract, identity, SQL, installer, and unrelated changes.

- 235 changed C# files match HEAD after reversing Worker and Wizard namespace moves, the approved renames, `sealed` on test classes, and the four `private` members.
- The remaining production differences are the approved extractions (person-photo interfaces and the no-op type, `CoreAckSyncResult`, `CorePullSyncResult`), removal of both `CreateDefault` methods, removal of the moved HTTP models from `ClinicApiModels.cs`, and the `Dentrooper360SyncService.Worker.Worker` qualification in `RuntimeCharacterizationTests`.
- Deleted production files are the pre-rename engine and orchestrator sources, the three pull payload files, `ClinicAuthModels.cs`, `UserLicenseActivation.cs`, and the nested installer workflow. Replacement files are the renamed types and the contract files above.
- No `.csproj`, `.wixproj`, `.wxs`, or `.sql` file differs from HEAD. The Wizard `sql` directory still contains 56 files.
- The only CI change inside `sync-service` is the deletion of `sync-service/.github/workflows/installer.yml`. Root `.github` workflows were not edited.
- `AGENTS.md`, `sync-service/AGENTS.md`, `docs/maintenance/cleanup-plan.md`, and `sync-service/docs/maintenance/cleanup-plan.md` were not edited.

## Initial versus final verification

SS-B00 is the comparison baseline. Warning identity for every NU1902/NU1903 line is `System.Security.Cryptography.Pkcs` 9.0.11. NU1902 is GHSA-2fmv-rv2c-59x7 (moderate). NU1903 is GHSA-846f-f764-76mx (high). Solution builds report those warnings on `Dentrooper360SyncService.Worker.csproj` and `Dentrooper360SyncService.Tests.csproj`. A non-zero NuGet audit for only those advisories is the baseline, not a new failure.

| Command | Exit | Warnings | Result | Versus SS-B00 |
| --- | --- | --- | --- | --- |
| `dotnet --version` | 0 | None | `10.0.402` | Same SDK. |
| `dotnet build Dentrooper360SyncService.slnx -c Debug --nologo` | 0 | 8 (NU1902 and NU1903). 0 errors. Elapsed 00:00:10.45. | Build succeeded. | Same warning identity and count. |
| `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` | 0 | 8 (same NU1902/NU1903 identities). 0 errors. Elapsed 00:00:04.15. | Build succeeded. | Same warning identity and count. |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 0 | 8 log lines, NU1902 and NU1903 on Worker and Tests. No other warning codes. | Failed 0, Passed 162, Skipped 0, Total 162. Duration 617 ms. | Same counts. |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 15, Skipped 0, Total 15. Duration 151 ms. | Same counts. |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~LifecycleIntegrationTests"` | 0 | None in the log. | Failed 0, Passed 159, Skipped 0, Total 159. Duration 579 ms. | Same counts. |
| `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 21, Skipped 0, Total 21. Duration 1 s. | Same counts. |
| `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` | 0 | 0 warnings, 0 errors. Elapsed 00:00:01.82. | Build succeeded. Output `Dentrooper360SyncService.Manager.exe`. | Same warning count. |
| `powershell -NoProfile -File ../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Root . -OutputDirectory artifacts/audit` | 1 | Audit findings, not compile warnings. | 4 findings, all `System.Security.Cryptography.Pkcs` 9.0.11: high GHSA-846f-f764-76mx and moderate GHSA-2fmv-rv2c-59x7, each on Worker and on `Dentrooper360SyncService.Tests`. | Same findings. Exit 1 is the baseline. |
| `dotnet build src/Dentrooper360SyncService.Installer/Dentrooper360SyncService.Installer.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:20.09. | Local compile succeeded. Output `src/Dentrooper360SyncService.Installer/bin/Release/Dentrooper360SyncService.msi`. | Same warning count and package identity below. |
| `dotnet build src/Dentrooper360SyncService.Bundle/Dentrooper360SyncService.Bundle.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:33.67. | Local compile succeeded. Output `src/Dentrooper360SyncService.Bundle/bin/Release/Dentrooper360SyncServiceSetup.exe`. | Same warning count and package identity below. |

Safe-test total remains 162 + 15 + 159 + 21 = 357 passed, 0 failed, 0 skipped.

Package and assembly identity:

| Item | SS-B08 result | Versus SS-B00 |
| --- | --- | --- |
| Worker `AssemblyName` / executable | `Dentrooper360SyncService` / `Dentrooper360SyncService.exe` | Unchanged |
| Worker `RootNamespace` | `Dentrooper360SyncService` | Unchanged |
| Worker `Version` / FileVersion | `1.0.2` / `1.0.2.0` | Unchanged |
| Worker informational ProductVersion | `1.0.2+4a0e7d3a8a49087fafd01791fc3cc04519b993b4` | Suffix follows current HEAD. The `Version` property was not changed. |
| Worker `InternalsVisibleTo` | `Dentrooper360SyncService.Tests` | Unchanged |
| Wizard `AssemblyName` / executable | `Dentrooper360SyncService.Wizard` / `Dentrooper360SyncService.Wizard.exe` | Unchanged |
| Wizard `Version` / FileVersion | `1.0.2` / `1.0.2.0` | Unchanged |
| Wizard `InternalsVisibleTo` | `Dentrooper360SyncService.Wizard.Tests` | Unchanged |
| Service name | `Dentrooper360SyncService` | Unchanged |
| MSI | ProductName `Dentrooper 360 Synchronization Service`, ProductVersion `1.0.2`, UpgradeCode `{6F1C2A84-9B37-4E5D-A1C8-3D7E9F0B2A46}` | Unchanged |
| Bundle | `Dentrooper360SyncServiceSetup.exe`, FileVersion `1.0.2`, ProductVersion `1.0.2` | Unchanged |
| Authenticode | Worker exe, Wizard exe, Manager exe, MSI, and bundle are `NotSigned` | Same optional unsigned path. No production credentials were used. |

`Bundle.wxs` still names `.NET Desktop Runtime 10.0.9 (x64)` and was not edited. The bundle log contains no redistributable download. `windowsdesktop-runtime-10.0.9-win-x64.exe` is still under `src/Dentrooper360SyncService.Bundle/obj/Release/redist` (last write 2026-11-19).

## Operational compatibility

Preserved:

- Service name `Dentrooper360SyncService` in `Program.cs`. Executable names above. `InternalsVisibleTo` targets. Assembly and root namespace identity. Package version `1.0.2`.
- SQL scripts under `Wizard/sql`. WiX sources, including service install name, product name, upgrade code, and the 10.0.9 desktop runtime pin.
- IPC pipe name `Dentrooper360SyncService.Management` and operation strings `GetStatus`, `TriggerSync`, `ReloadHostSettings`, and `InvalidateCaches` in `ManagementIpcProtocol`. That file is unchanged.
- Cloud API-key fallback in `TenantClinicSettingsResolver`: a tenant Clinic API key is used when present, and host `Clinic:ApiKey` is the fallback. The same resolver still falls back from a missing or rejected tenant URL to `Clinic:BaseUrl`. The diff in that file is the namespace only.
- Photo start remains fire-and-forget. `ClinicSyncEngine` still contains `_ = photoSyncOrchestrator.StartAsync(...)`. `StartAsync` returns `Task.CompletedTask` when the per-customer gate is busy and otherwise returns `Task.Run` with `CancellationToken.None`.
- Sync semantics, AsyncLocal tenant runtime, DI singleton registrations for the renamed engine and orchestrator, and serialized HTTP members.

`UserLicenseActivation` and both `CreateDefault` methods were removed only after SS-B07 found no production, test, reflection, configuration, or packaging consumer. `Registrations` remains on both handler types.

## MSI and Bundle compilation is not install or upgrade verification

Local compilation of `Dentrooper360SyncService.msi` and `Dentrooper360SyncServiceSetup.exe` shows that the WiX projects still build and that the package identity above is present. It does not install the product, upgrade an existing installation, register the Windows service, provision SQL, or prove bootstrapper behavior on a machine. Install and upgrade were not verified.

## Deferred findings, blocked tasks, and verification limitations

Blocked tasks: none.

No new pre-existing defect was confirmed in this inspection, so `docs/maintenance/known-issues.md` was not given a new ISSUE id. ISSUE-017 through ISSUE-029 stay in that register and were not fixed. ISSUE-024 and ISSUE-027 were not rewritten. Historical `codebase-assessment.md` was not rewritten.

Still deferred, and not part of this standardization:

- Ambient tenant redesign (SS-DEC-002).
- Background photo lifetime investigation.
- SID and ACL helper consolidation.
- Dependency upgrades, including the known `System.Security.Cryptography.Pkcs` 9.0.11 advisories.
- Customer-default-currency processing.
- Changing the Cloud credential fallback.

Verification limitations:

- `PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` were not run.
- Installers were not installed and were not used to upgrade.
- `Publish-Artifacts.ps1` was not run as an install.
- SQL was not provisioned or executed.
- The Windows service was not registered.
- Signing used no production credentials.
- `mobile-app` and `backend-api` were not edited and were not part of this verification. Their existing working-tree changes were left in place.

## Cleanup protocol

The root cleanup protocol remains **Active**. `AGENTS.md` and `sync-service/AGENTS.md` still point at the cleanup plans. Those references were not removed. This report does not retire the protocol.
