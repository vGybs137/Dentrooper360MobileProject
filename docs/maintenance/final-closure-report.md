# Final Closure Report

| Field | Value |
| --- | --- |
| Document | Final standardization verification and closure |
| Date | 2026-12-17 |
| Role | Independent verification of the committed simplification range, then governance preparation |
| Branch | `refactor/codebase-standrization` |
| Reviewed range | `481591bc40ffc54b5dfe7150d21fdad660424bf3` (exclusive) through `be9bb7b3feb70be030753ddccf71d6d912d86eca` |
| Committed tip at review | `be9bb7b3feb70be030753ddccf71d6d912d86eca` |
| Cleanup protocol | Retired on 2026-12-17 by maintainer acceptance of this report. |
| Acceptance | Accepted by the maintainer on 2026-12-17 for `backend-api`, `sync-service`, and `mobile-app`, including the verification limitations and deferred issues in this report. |
| Recommendation | The review recommended acceptance. The maintainer accepted it. That acceptance is not production readiness, defect remediation, or permission to resume the audit. |

The earlier [standardization closure report](standardization-closure-report.md) remains the evidence for the structural commits through `19c99eaa4e16c43e6b5ee2fbb89a9c909a02d155`. This report does not repeat that review. It verifies the commits after it.

## Formal acceptance

The maintainer accepted this report on 2026-12-17, together with the standardized and simplified codebase of all three projects. The acceptance includes the verification limitations in section 6 and the deferred issues in section 7.

Recorded with that acceptance:

- `docs/maintenance/cleanup-plan.md` is Retired.
- The three project cleanup plans are Closed. Their decision registers stay.
- The temporary closure gate was removed from root `AGENTS.md`.
- AUD-DEC-012 in the audit decision register, and the standardization-closure row in the audit progress baseline register, record the same acceptance.
- A03–A13 stay suspended under AUD-DEC-011.

Permanent engineering standards, architectural decisions, the known-issues register, Core database safety restrictions, and the historical evidence in the implementation and simplification reports stay in force. This acceptance does not authorize remediation and does not resume the audit.

## 1. Committed baselines

| Commit | Subject | What it contains |
| --- | --- | --- |
| `481591bc40ffc54b5dfe7150d21fdad660424bf3` | Parent of the reviewed range. Subject says the audit is suspended. | One file: `docs/maintenance/standardization-closure-report.md`. Parent is `19c99ea`. No product change. |
| `6dd6659c84e98660c0a9ae06cffa16359948116e` | Backend simplification | `CUTOVER.md` wording, removal of unused `ProviderRoleDefaults`, rename to `ProviderRoleIds.cs`, backend simplification report. |
| `83f95378f2b99986baf7ede0179a1cf3b7770d20` | Sync simplification | Unused `using` and `global using` deletions, one corrected commit-message quotation, sync simplification report. |
| `c81fa9d8c3dfdc395ab2c8ea61ab017ea04033a2` | Mobile simplification | Unused components, aliases, and a deprecated prop pair, plus the mobile simplification report. |
| `be9bb7b3feb70be030753ddccf71d6d912d86eca` | Audit suspension | `docs/audit/audit-plan.md`, `decision-register.md`, and `progress.md`. AUD-DEC-011. |

Product baselines that this range sits on, from the earlier closure:

| Project | Standardized product commit |
| --- | --- |
| Backend | `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc` |
| Mobile | `3497d55bd159ac95921a51ee137f35d44e20ed5c`, with CI restoration in `ed87b5538e6d70ffa8f2ff8fa98d332fa207e806` |
| Sync service | Wizard renames in `3497d55` and the remaining standardization in `e93c9e659d5be5d7cd9882c9b323a52b9681e920` |

The reviewed range contains no `.csproj`, solution, `package.json`, lockfile, workflow, `appsettings`, migration, `.sql`, `.wxs`, or `.wixproj` path.

## 2. What was verified

### 2.1 Backend `6dd6659`

`ProviderRoleDefaults` and its `Seed` array are gone. The remaining `ProviderRoleIds` and `ProviderRoleNormalizedNames` constants are unchanged. A repository search finds no C# reference to `ProviderRoleDefaults`. `RoleTableConfiguration.HasData` still seeds the same four rows: Reception/`RECEPTION`/`FullClinic`, Admit/`ADMIT`/`FullClinic`, Admin/`ADMIN`/`FullClinic`, and Provider/`PROVIDER`/`ProviderPanel`.

`CUTOVER.md` now says provider access tokens include `role`, `sync_scope`, `scope_version`, and `account_id` when known, and that device and core session tokens do not include the first three. `JwtTokenService.GenerateAccessToken`, `WriteCoreToken`, and `WriteDeviceToken` match that split. `SecurityClaimTypes` uses those claim names. Authorization behavior was not changed.

Empty directories left by the contract move are absent from the working tree: `Clinic.Sync/Core/Ack/Records`, `Clinic.Sync/Core/FirstSync/Records`, and `Clinic.Sync/Core/PersonPhotos`. Git does not track empty directories, so that cleanup has no blob.

### 2.2 Sync service `83f9537`

Every C# hunk in the commit is a deleted `using` or `global using`. A line classification of the product diff found 271 such lines and no other changed source line. `Program.cs` still calls `AddWindowsService`. The Release build succeeded, which is the check that those imports were unused. The implementation-report quotation now matches the committed frontend message: `refactor(frontend): complete codebase standardization and structural cleanup`.

No SQL text, project file, package reference, WiX source, or sync-ordering statement changed.

### 2.3 Mobile `c81fa9d`

Deleted files and aliases have no remaining importer under `mobile-app/src`:

- `PatientsListHeader` and `PaymentsListHeader`
- `AppointmentInlineSelect` and its barrel re-exports
- `security/clinicSwitch/switchClinic.ts` (the directory is gone). `@/security` still re-exports clinic switch and removal from `session/`
- `WeekPagerHandle`, `ADD_APPOINTMENT_SLOT_DURATION_MINUTES`, `TIME_GUTTER_LABEL_LINE_HEIGHT`, and `WEEK_TIME_GRID_GUTTER_WIDTH`

`AddAppointmentSheet` now passes `onInputFocus` and `onInputBlur`. Those props receive the same `handleNotesFocus` and `handleNotesBlur` handlers. `AddPatientAppointmentStep` already passed the current prop names. No remaining `onNotesFocus` or `onNotesBlur` call site exists in source.

No route, schema, storage key, or dependency file is in the commit. Installed versions were not changed.

### 2.4 Audit commit `be9bb7b`

Documentation only. A03–A13 are marked suspended. Requirements, findings, and recommendations were not deleted. The committed progress note said "Nothing was committed." That sentence described the working tree before the commit landed. The governance preparation corrects it to name `be9bb7b`.

### 2.5 Cross-project boundaries

The range does not move project references, `[JsonPropertyName]` attributes, HTTP routes, EF migrations, Wizard SQL, installer sources, package versions, or production configuration. Sync production `appsettings` are outside the diff. The earlier development log-category change remains the one authorized logging-filter edit from standardization, and it is not in this range.

Security behavior, tenant isolation, photo scheduling, credential fallback, and sync run order are outside this diff. The sync commit deletes imports only.

## 3. Verification evidence

Commands ran on 2026-12-17 against `be9bb7b`. SDK `10.0.402`, matching root `global.json`. Node `v24.22.1`, npm `11.19.1`. No SQL was executed against a Core database. Photo workflow tests, lifecycle integration tests, installers, service registration, and WiX compilation were not run.

Restore hit truncated NuGet downloads and then completed. Both solution builds succeeded after that.

| Check | Result | Baseline it matches |
| --- | --- | --- |
| Backend Debug build, `dotnet build Clinic.slnx -c Debug --no-incremental --nologo` | Exit 0. 0 errors, 1 warning. | `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(174,9)`. |
| Backend filtered tests, `FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests`, `--no-build` | Exit 1. Failed 1, Passed 344, Skipped 1, Total 346. Duration 10 s. | Failure: `Payment_MissingRequiredCurrency_SkipsTheRow`, `Assert.NotEmpty()` at line 888. Skip: `SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`. ISSUE-001 / ISSUE-014. |
| Backend Release build | Exit 0. Same single warning. | Same warning identity. |
| Sync Release build, `Dentrooper360SyncService.slnx` | Exit 0. 0 errors, 8 warnings. | NU1902 and NU1903 for `System.Security.Cryptography.Pkcs` 9.0.11 (`GHSA-2fmv-rv2c-59x7`, `GHSA-846f-f764-76mx`) on Worker and Worker tests. ISSUE-019. |
| Sync Worker tests, photo workflow excluded | Passed 162, Failed 0, Total 162. | Same counts. |
| Sync tests | Passed 15, Failed 0, Total 15. | Same counts. |
| Wizard tests, `LifecycleIntegrationTests` excluded | Passed 159, Failed 0, Total 159. | Same counts. |
| Management tests | Passed 21, Failed 0, Total 21. | Same counts. |
| Mobile `npm run typecheck` | Exit 0. | Same as the closure review. |
| Mobile `npm run test:hardening` | Exit 0. `hardening: all mobile unit tests passed`. | Includes the expected `[ClinicSync] Profile photo backfill stopped ApiError: timeout`. |
| Mobile `npm run i18n:check` | Exit 0. `fr/ar cover all 12 en namespaces`. | Same. |
| Mobile `npm run lint:ci` | Exit 1. `eslint: 134 errors, 72 warnings, 6 suppressed`. | Added groups only: `ThemedText.tsx` `react-hooks/rules-of-hooks` and `ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps` for `managerVersion`. ISSUE-031 / ISSUE-033. |

Safe sync total: 357 passed, 0 failed.

## 4. Acceptance recommendation

No product regression and no unauthorized behavior change was found that must be corrected before standardization can be accepted.

| Scope | Recommendation |
| --- | --- |
| Backend | Accept `6dd6659` on top of `70c45fb`. The removed type had no C# consumer. The live EF seed is unchanged. Filtered tests match the known failure and skip. |
| Mobile | Accept `c81fa9d` on top of `3497d55`. Removals are unused aliases and wrappers. The notes keyboard handlers are the same functions under the current prop names. Deferred extractions FE-B04.2, FE-B05, FE-B06.2, and FE-B07 stay deferred. |
| Sync service | Accept `83f9537` on top of `e93c9e6`. The diff is unused imports plus a documentation quotation. Filtered tests match. Operational files were not edited. |
| Audit suspension | Accept `be9bb7b` as the record of AUD-DEC-011. It does not start feature work and it does not resume A03. |
| Ecosystem | Accept standardization closure, including the final simplification. Retire the cleanup protocol only when the maintainer records that acceptance. |

These items must be acknowledged with the acceptance. They are not blockers and they are not passed checks:

1. Full CI is not green. Backend and sync workflows can still execute destructive tests. Local filtered results do not cover those tests.
2. Install, upgrade, MSI compile, and bundle compile were not repeated in this review.
3. Mobile native compile, a device or emulator pass, web export, and `npm audit` were not run.
4. The backend NuGet audit script was not re-run. No package file changed in the range. The simplification report's High `GHSA-jhxf-6qff-p2jg` finding on `Microsoft.Bcl.Cryptography` 10.0.2 remains the recorded identity (ISSUE-004).
5. Pre-existing defects stay in the known-issues register.
6. `481591bc` has a broader subject line than its single-file contents. History should stay as it is.

## 5. Confirmed regressions

None in this range.

The payment-test failure, the xUnit warning, the package advisories, the lint baseline mismatch, and the excluded destructive tests were already the baselines. They are pre-existing.

## 6. Remaining limitations

| Check | This review |
| --- | --- |
| Backend Debug build, Release build, and filtered tests | Executed. Match the baseline. |
| Backend NuGet audit script | Not executed. Packages in the range are unchanged. |
| Backend photo SQL test and SQL benchmark | Not executed. |
| Sync Release build and 357 filtered tests | Executed. Match the baseline. |
| Photo workflow tests, lifecycle tests, WiX, install, upgrade, service registration | Not executed. |
| Mobile typecheck, hardening, i18n, lint | Executed. Match the baseline. |
| Mobile audit, web export, native compile, visual pass | Not executed. |
| GitHub Actions logs | Not re-downloaded. |
| OpenAPI snapshot | Not generated. Contract types and routes are outside the diff. |
| Core SQL | Not run. |

## 7. Deferred issues before production

The [known-issues register](known-issues.md) is the full list. ISSUE-001 through ISSUE-048 remain. Five are Remediated. The rest are Deferred. Accepting this report does not authorize fixing them.

These unresolved items need a separate decision before a production deployment. They are grouped from the register, not re-investigated here.

| Area | Issues | Why they matter before production |
| --- | --- | --- |
| Dependency advisories | ISSUE-004, ISSUE-019, ISSUE-032 | High or critical advisories remain. Upgrades were forbidden during cleanup and still need their own task. |
| Authentication and tenant writes | ISSUE-005, ISSUE-006 | Legacy password hashes stay valid by design. Login-success, login-failure, and password-hash updates still look up a provider by id without a customer predicate. |
| Sync transport and secrets | ISSUE-020, ISSUE-021, ISSUE-022, ISSUE-023 | SQL clients trust the server certificate. The runtime SQL password is derived from the login identity. License decryption uses TripleDES. A Cloud tenant can fall back to the host Clinic API key. |
| Destructive tests in default and CI runs | ISSUE-008, ISSUE-017, ISSUE-018, ISSUE-047, ISSUE-048 | Unfiltered `dotnet test` can drop a local catalog, provision SQL, or write ProgramData. The sync workflow does not skip those tests. ISSUE-047 is a stale assertion that fails when the lifecycle fact runs. |
| Payment persistence versus its test | ISSUE-001, ISSUE-014 | The filtered suite fails because missing-currency payment rows do not produce the error codes the test expects. |
| User-visible mobile defect | ISSUE-033 | `ThemedText` calls a hook after an early return. Lint reports it. Runtime impact was not re-checked. |
| Swallowed operational failures | ISSUE-010, ISSUE-040 | Auth audit persistence failures and mobile background sync failures are caught and the flow continues. |
| Development logging | ISSUE-042 | Development API logs can include clinical fields outside the redacted key set. |

Lower-severity register items, including wording, unused enum members, and documentation residuals, stay deferred. They are not repeated here. ISSUE-045's missing `reset-project` script remains a tooling residual. The README tells contributors not to run it.

## 8. Governance prepared for acceptance

These edits are in the working tree on top of `be9bb7b`. They are not committed. Product code, dependencies, schemas, API contracts, CI workflows, and application behavior were not modified.

| Change | Where |
| --- | --- |
| Removed the active-cleanup sections from agent instructions. Permanent engineering rules stay. | `AGENTS.md`, `backend-api/AGENTS.md`, `sync-service/AGENTS.md`, `mobile-app/AGENTS.md` |
| Recorded REQ-042. The wording is the text in system-assessment section 20.7. | Root `AGENTS.md` section "Core database safety". Sync `AGENTS.md` engineering rules, including the Wizard SQL package. |
| Recorded that A03–A13 cannot resume without explicit maintainer authorization. | Root `AGENTS.md`, `docs/audit/audit-protocol.md`, `evaluation-framework.md`, `audit-plan.md`, `progress.md`, and system-assessment sections 20.7 and 20.8. |
| Prepared cleanup status for retirement. Formal acceptance then set the root protocol to Retired and the project plans to Closed. | `docs/maintenance/cleanup-plan.md` and the three project cleanup plans. |
| Marked implementation plans historical. Decision identifiers stay. | Backend, sync, and mobile `docs/maintenance/implementation-plan.md`. |
| Kept the known-issues register. Corrected the stale "no findings" introduction and the "active cleanup scope" upgrade wording. Issue bodies stay. | `docs/maintenance/known-issues.md` |
| Corrected the suspension note that said nothing was committed. | `docs/audit/progress.md` |
| The temporary closure gate was removed from root `AGENTS.md` when the maintainer accepted this report. | Root `AGENTS.md`. |

Standing product constraints that were written as cleanup-only rules now stay in the sync instructions until a separate task changes them: the Cloud credential fallback, background photo execution, and separate SID and ACL helpers. That matches SS-DEC-002, SS-DEC-005, and SS-DEC-011.

Project agent files still point at the root instructions and the engineering principles. That layering stays. The removed text was the temporary cleanup procedure.

The maintainer accepted this report on 2026-12-17. The root cleanup protocol is Retired, and the temporary closure paragraph has been removed from root `AGENTS.md`. Those documentation edits are uncommitted.

## 9. Guide for later development

Read these before changing code:

1. [Engineering principles](../engineering/principles.md). EP-001–EP-020 are the permanent standards. Security and privacy, then correctness, then contract compatibility, outrank simplicity.
2. Root [AGENTS.md](../../AGENTS.md), then the `AGENTS.md` in the project being edited.
3. That project's `docs/engineering/architecture.md`, `coding-standards.md`, and `project-structure.md`.
4. For `mobile-app`, the Expo SDK 57 docs named in `mobile-app/AGENTS.md`, and `mobile-app/CURSOR.md` as the tool entry point. `CURSOR.md` does not replace `AGENTS.md`.
5. [Known issues](known-issues.md) before treating a failing test, lint result, or advisory as a new regression.
6. `docs/audit/` for requirements and recommendations. AUD-DEC-011 suspends A03–A13. A recommendation row is not permission to implement it.

Cleanup plans, implementation plans, assessments, and simplification reports are historical records of decisions and evidence. They are not a queue of remaining cleanup work.

Do not execute SQL against any Core database. Do not resume the comprehensive audit without an explicit maintainer decision. Do not fix a deferred issue inside an unrelated feature change.

## 10. Maintainer decision

Accepted on 2026-12-17. The standardized and simplified codebase is the accepted tree. ISSUE-001 through ISSUE-048 stay on their current statuses. Commit history is unchanged. A03 remains suspended.

This acceptance is recorded in the working tree and has not been committed, pushed, merged, or deployed.
