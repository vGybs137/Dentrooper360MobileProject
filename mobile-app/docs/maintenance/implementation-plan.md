# Mobile Frontend Standardization Implementation Plan

## 1. Document status

| Field | Value |
| --- | --- |
| Document | Mobile frontend standardization implementation plan |
| Role | Approved execution plan and living progress tracker |
| Status | Historical. Execution is recorded in the implementation report. Not an authorization for new work. |
| Scope | `mobile-app` only |
| Commits | Not authorized. Do not commit, push, merge, or deploy from this plan. |
| Branch at approval | `refactor/codebase-standrization` |
| HEAD at approval | `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc` |
| Working tree at approval | Clean |
| Governing documents | Root `AGENTS.md`, `docs/engineering/principles.md`, `docs/maintenance/cleanup-plan.md`; `mobile-app/AGENTS.md`, `mobile-app/docs/maintenance/cleanup-plan.md`, `mobile-app/docs/maintenance/ci-remediation.md` |
| Source | Approved frontend standardization plan |
| Final report | `mobile-app/docs/maintenance/implementation-report.md`, created only in FE-B09 |
| Historical assessment | Preserved at `mobile-app/docs/maintenance/codebase-assessment.md` (assessed commit `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8`). Not a fresh baseline. |

Historical as of 2026-12-17. Later sentences that describe this file as a living execution tracker describe it while the batches were running. The maintainer retired the cleanup protocol on 2026-12-17 by accepting `docs/maintenance/final-closure-report.md`. This plan is not an instruction to continue cleanup.

This file is the progress tracker. Later phases must update the progress table and the status field of the phase they execute. They must record verification results, deferrals, and blockers here. They must not create `implementation-report.md` before FE-B09. This plan-writing phase does not implement CI remediation or any structural batch.

Approved decisions FE-DEC-001 through FE-DEC-019 remain in force. Cleanup stays inside `mobile-app`, except the authorized root known-issues update during CI remediation and any later recording of newly discovered pre-existing defects. No dependency upgrades, bug fixes, CI weakening, native-permission changes, schema or migration changes, storage-key changes, or LICENSE changes.

Allowed status values for later updates: Pending, In progress, Completed, Deferred, Blocked.

## 2. Progress

| ID | Phase | Status | Notes |
| --- | --- | --- | --- |
| write-plan | Write implementation plan | Completed | This file. No application, package, lockfile, CI, or known-issues edits. |
| FE-DEC-003 | CI tooling remediation | Completed | Scripts and engine pins restored in `package.json`. `npm run typecheck` exit 0. `npm run lint:ci` exit 1 (ISSUE-031/033). `npm audit --json` exit 1, 38 advisories (ISSUE-032). Lockfile unchanged. Maintainer accepted this changeset. FE-B00 baseline is in section 10. FE-B01 is recorded in section 11. |
| FE-B00 | Baseline verification | Completed | Recorded 2026-12-17. Mobile-app tree matches `963de4d` and `1c77f21`. Typecheck, hardening, six extra tests, i18n, Android JS export, and iOS JS export exit 0. `lint:ci` exit 1 (ISSUE-031/033). `npm audit --json` exit 1, 38 advisories (ISSUE-032). Web export exit 1. FE-B01 has not started. |
| FE-B01 | Documentation alignment | Completed | 2026-12-17. Updated `mobile-app/README.md` and `mobile-app/src/security/MODULE.md`. `mobile-app/AGENTS.md` and `mobile-app/CURSOR.md` already matched the approved docs and were left unchanged. No application or config behavior change. |
| FE-B02 | Naming, formatting, and import consistency | Completed | 2026-12-17. Import specifiers only. Typecheck, hardening, and i18n exit 0. `lint:ci` exit 1 with the same two added groups as FE-B00. Android JS export exit 0. FE-B03 has not started. |
| FE-B03 | Barrel cycles and type ownership | Completed | 2026-12-17. Import specifiers only. Typecheck, hardening, i18n, and scheduleEvents exit 0. `lint:ci` exit 1 with the same two added groups as FE-B02. Android JS export exit 0 (3378 modules). FE-B04 has not started. |
| FE-B04 | Shared UI organization | Completed for the safe rename; Deferred for the wrapper | 2026-12-17. FE-B04.1 rename completed. FE-B04.2 wrapper deferred: iOS runtime visual evidence is unavailable on this Windows host, and FE-DEC-006 requires visual and lifecycle evidence on both production platforms. FE-B05 has not started. |
| FE-B05 | Auth and startup route extraction | Deferred | 2026-12-17. iOS lifecycle/runtime evidence is unavailable on this Windows host, so splash timing, biometric unlock, pairing params, session restore, and navigation redirects cannot be shown equivalent. Routes stay in place. FE-B06 has not started. |
| FE-B06 | Security and session ownership | Completed for the mapping; Deferred for relocation | 2026-12-17. Mapping recorded in section 16. Relocation deferred: iOS runtime evidence is unavailable, and dynamic `import()` cycle breakers plus module-level singletons mean `deviceId`, `sessionRefresh`, `persistSession`, vault modules, and session orchestrators cannot be shown equivalent. No files moved. FE-B07 has not started. |
| FE-B07 | Selective large-module decomposition | Deferred | 2026-12-17. No extraction. No colocated test executes the quick-add parser or the add-patient and add-appointment form hooks. `scripts/test-quick-add-parser.ts` remains outside `scripts/run-hardening-tests.mts` (ISSUE-037). Auth routes stay under the FE-B05 deferral. Persistence, session switch, and composing screens were not split. Parser algorithms, form state, effects, and database writes were not changed. FE-B08 has not started. |
| FE-B08 | Proven-safe unused-code removal | Completed | 2026-12-17. Removed four unreferenced files and three unused constants after a fresh search. Typecheck, hardening, and i18n exit 0. `lint:ci` exit 1 with the same two added groups; baseline unchanged. Android JS export exit 0 (3378 modules). FE-B09 has not started. |
| FE-B09 | Final verification and report | Completed | 2026-12-17. Re-ran the FE-B00 command set. Typecheck, hardening, six omitted tests, i18n, Android JS export, and iOS JS export exit 0. `lint:ci` exit 1 with the same two added groups. `npm audit --json` exit 1, 38 advisories. Web export was not re-run. Native compile and device visual checks were not run. Report: `implementation-report.md`. Cleanup protocol stays Active. |

## 3. Current state

Approval-time notes are historical. They were re-verified in FE-DEC-003 and again in FE-B00. The live baseline is section 10. FE-B01, FE-B02, and FE-B03 are complete. FE-B04.1 is complete and FE-B04.2 is deferred. FE-B05 is deferred. FE-B06 mapping is completed and relocation is deferred. FE-B07 is deferred. FE-B08 is complete. FE-B09 is complete. Results are in section 19. The committed frontend baseline is `3497d55bd159ac95921a51ee137f35d44e20ed5c`. Closure notes, CI evidence, and the future assessment obligations for the deferred batches are in section 7 of this file and in `mobile-app/docs/maintenance/implementation-report.md`. Do not treat the approval snapshot or the historical assessment as the live baseline.

- At plan approval: branch `refactor/codebase-standrization`, HEAD `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc`, working tree clean. At that time `package.json` lacked `engines`, `typecheck`, and `lint:ci`. Those were restored in `ed87b55`. `CLAUDE.md` is absent. This implementation plan is the tracker created by write-plan.
- FE-B00, recorded 2026-12-17: same branch. Commands started at `963de4d3a9701810771bbe5726f8cb9663b8537c`. When this section was written, `git rev-parse HEAD` was `1c77f210efce67a46ec084567cdc450c8c580f3a`. That later commit does not change `mobile-app` (`git diff 963de4d3a9701810771bbe5726f8cb9663b8537c HEAD -- mobile-app` was empty).
- Installed stack matches Expo SDK 57 docs (`https://docs.expo.dev/versions/v57.0.0/`, SDK 57.0.0 targets React Native 0.86 and Node.js 22.13.x minimum): `expo` 57.0.15, `react-native` 0.86.2, `expo-router` 57.0.15, TypeScript 6.0.3. Local Node `v24.22.1`, npm `11.19.1`. `mobile-app/.nvmrc` is `24.22.1`. Nothing was upgraded.
- `package.json` has `engines.node` `24.22.1`, `engines.npm` `11.19.1`, `"typecheck": "tsc --noEmit"`, and `"lint:ci": "node scripts/check-lint-baseline.mjs"`.
- Android SDK `C:\Users\User\AppData\Local\Android\Sdk` (`ANDROID_HOME`). `adb devices` listed no attached device. AVD `Medium_Phone_API_37.0` exists. `mobile-app/android` exists. `mobile-app/ios` does not. `xcodebuild` is not on this Windows host. The emulator was not started and no native build was run.
- Working-tree changes outside `mobile-app` are sync-service files this phase did not touch, including untracked `sync-service/docs/maintenance/implementation-plan.md`. The exact `git status --short` is in section 10.

## 4. Execution order and the CI acceptance gate

Execute in this order:

1. write-plan (this document). Completed.
2. FE-DEC-003 CI tooling remediation, as its own changeset.
3. Maintainer acceptance of that isolated changeset.
4. FE-B00, then FE-B01, FE-B02, FE-B03, FE-B04, FE-B05, FE-B06, FE-B07, FE-B08, FE-B09.
5. `mobile-app/docs/maintenance/implementation-report.md` is written inside FE-B09 only.

CI remediation is a separate changeset. Maintainer acceptance of that changeset is recorded: the CI commit was made and the maintainer ordered the remaining phases. FE-B00, FE-B01, FE-B02, and FE-B03 are complete. FE-B04.1 is complete and FE-B04.2 is deferred. FE-B05 is deferred. FE-B06 mapping is completed and relocation is deferred. FE-B07 is deferred. FE-B08 is complete. FE-B09 is complete. This file tracks the completed and deferred phases. The report is `mobile-app/docs/maintenance/implementation-report.md`.

Pause only for material conflicts or unresolved regressions. When a later high-risk task is deferred, continue independent authorized work. Stop the affected change and escalate when behavioral or visual equivalence cannot be established (CL-012).

```mermaid
flowchart TD
  PlanApproval[MaintainerPlanApproval]
  WritePlan[WriteImplementationPlan]
  CiRemediation[CIRemediationFEDEC003]
  CiAcceptance[MaintainerCIAcceptance]
  B00[FE-B00Baseline]
  B01[FE-B01Docs]
  B02[FE-B02NamingImports]
  B03[FE-B03BarrelsTypes]
  B04[FE-B04SharedUI]
  B05[FE-B05AuthStartup]
  B06[FE-B06SecuritySession]
  B07[FE-B07LargeModules]
  B08[FE-B08UnusedCode]
  B09[FE-B09FinalVerification]
  Report[WriteImplementationReport]

  PlanApproval --> WritePlan --> CiRemediation --> CiAcceptance --> B00 --> B01 --> B02 --> B03 --> B04 --> B05 --> B06 --> B07 --> B08 --> B09 --> Report
```

Lint rule for every phase that can change diagnostic identity: remap baseline identities only after a reviewed one-to-one path or source correspondence. Never regenerate the baseline to hide existing or new violations. Pre-existing lint mismatch ISSUE-031 / ISSUE-033 stays visible.

## 5. Decisions that remain in force

| ID | Direction | Disposition |
| --- | --- | --- |
| FE-DEC-001 | Retain technical-layer architecture with explicit ownership | Apply |
| FE-DEC-002 | Proven-safe unused code removal | Conditional |
| FE-DEC-003 | Separate CI tooling remediation before cleanup | Separate changeset; gate before FE-B00 |
| FE-DEC-004 | Reviewed mechanical lint baseline adjustments | No hiding violations |
| FE-DEC-005 | Controlled auth/startup screen extraction | Conditional on lifecycle evidence |
| FE-DEC-006 | Shared clinical tab wrapper | Conditional on visual and lifecycle evidence |
| FE-DEC-007 | Selective behavior-preserving decomposition | Conditional |
| FE-DEC-008 | EditorConfig; defer Prettier enforcement | Apply non-breaking preferences |
| FE-DEC-009 | Android and iOS production only | Retain existing web code and config |
| FE-DEC-010 | Investigate microphone permission separately | Preserve now |
| FE-DEC-011 | Separate high-priority npm remediation planning | No upgrades |
| FE-DEC-012 | Retain SecureStore; separate storage responsibilities long term | Defer migration |
| FE-DEC-013 | Preserve license pending review | No license changes |
| FE-DEC-014 | Import consistency and safe structural cycle removal | Conditional |
| FE-DEC-015 | Security and session ownership alignment | Conditional on runtime equivalence |
| FE-DEC-016 | Retain state libraries and ownership | Apply |
| FE-DEC-017 | Existing NativeWind and tokens | Preserve visuals |
| FE-DEC-018 | TypeScript and React conventions | Apply |
| FE-DEC-019 | Functional, visual, and native verification | Mandatory evidence or defer |

`mobile-app/AGENTS.md` stays authoritative and keeps the Expo SDK 57 requirement. `mobile-app/CURSOR.md` stays the consolidated tool entry. Do not recreate `CLAUDE.md`.

## 6. Compatibility boundaries

Preserve:

- Expo, React Native, and TypeScript versions, and the existing dependency set.
- Navigation paths, params, deep links, and route default exports named by a batch as protected.
- Auth, session, tenant, and sync behavior, including initialization order.
- Watermelon schema, migrations, SQLCipher, clinic file identities, and storage keys.
- Native permissions, plugins, and identities.
- Existing web implementations. Android and iOS remain the production targets. Web is not a production target.
- React hook order, component identity, splash and biometric timing, and platform resolution.
- Public barrel exports and compatibility aliases unless a batch explicitly proves a surface is unused and not a public compatibility surface.

Do not modify business rules, algorithms, or operational semantics. Do not fix pre-existing defects. Record them in `docs/maintenance/known-issues.md` without overwriting concurrent entries and without turning the finding into a fix. Correct only regressions introduced by this work.

## 7. Deferred by policy unless evidence appears

- Clinical tab wrapper consolidation without both Android and iOS visual and lifecycle evidence (FE-B04.2).
- Auth and startup extraction without navigation and lifecycle evidence (FE-B05). On this host, iOS runtime is unavailable, so the default is deferral.
- Security and session implementation moves without runtime and import-order proof (FE-B06.2).
- Large-module splits without regression evidence (FE-B07).
- Pre-existing defects ISSUE-030 through ISSUE-046, except the ISSUE-030 status update during CI remediation.
- npm audit remediation, ThemedText hook repair, lint-baseline refresh, permission changes, storage migration, and LICENSE change.
- Adding the six omitted colocated tests to the CI hardening list. That would change the verification contract (assessment FE-007). Run them as extra local checks only.

A deferred task stays recorded in this file. Do not silently drop it, and do not implement it under a different batch without the evidence the deferral requires.

### Future assessment obligation

Closure on 2026-12-17 does not complete these batches and does not authorize the extractions. A later maintainer-authorized task must reassess each one before any implementation:

- FE-B04.2 — reassess only when Android and iOS visual and lifecycle evidence can be collected for the patients, payments, and recalls routes against the current layouts. Settings and schedule layouts are different and are not part of that wrapper.
- FE-B05 — reassess only when splash timing, biometric unlock, pairing parameters, session restore, and navigation redirects can be shown equivalent on both production platforms. Until then the route files stay in `src/app`.
- FE-B06.2 — reassess only when runtime and import-order proof covers the dynamic `import()` cycle breakers and the module singletons (`recyclePromise`, `unlockPromise`, and the session-lock tail) for `deviceId`, `sessionRefresh`, `persistSession`, the vault modules, and the session orchestrators.
- FE-B07 — reassess only when regression evidence covers `parseQuickAddAppointment.ts`, `useAddPatientForm.ts`, and `useAddAppointmentForm.ts`. `scripts/test-quick-add-parser.ts` remains outside the hardening runner (ISSUE-037). Persistence, clinic switch, and composing screens stay unsplit until that evidence exists.

## 8. Verification after structural batches

Run from `mobile-app` after each structural batch FE-B00 through FE-B09, and compare with the FE-B00 baseline once that baseline exists. FE-B00 establishes the baseline; it does not compare against itself. CI remediation uses the separate command list in its own section.

| Purpose | Command or check |
| --- | --- |
| Diff inspection | Inspect `git diff` for unintended behavior, route, schema, native, or dependency drift. |
| Typecheck | `npm run typecheck` |
| Hardening | `npm run test:hardening` |
| Omitted colocated tests | The six tests omitted from the hardening list: `mobile-app/src/helpers/sync/offlineHelpers.test.ts`, `mobile-app/src/helpers/schedule/calendar/timedEventLayout/overlap.test.ts`, `mobile-app/src/helpers/schedule/scheduleEvents.test.ts`, `mobile-app/src/helpers/schedule/calendar/timedEventLayout/layoutTimedDayColumn.test.ts`, `mobile-app/src/helpers/schedule/monthViewLayout.test.ts`, `mobile-app/src/helpers/schedule/calendar/timedEventLayout/assignColumns.test.ts`. Record the exact invocation in FE-B00 and reuse it. Do not add them to `scripts/run-hardening-tests.mts`. |
| Localization | `npm run i18n:check` |
| Lint gate | `npm run lint:ci`, compared by diagnostic identity, not by counts alone. |
| Android JS export | `npx expo export --platform android --output-dir artifacts/android-export` |
| iOS JS export | Attempt an iOS JS export. Do not treat a JS export as a native build. |
| Native Android | Compile and emulator checks when the change is UI, auth, or lifecycle related. Planning-time device: AVD `Medium_Phone_API_37.0` exists; no device was attached. |
| Regressions | Correct only regressions introduced by this work. |
| Tracker | Update the task status in this file. |

`npm audit --json` is part of CI remediation verification and the FE-B00 archive. It is not an extra per-batch structural command beyond FE-B00 and the FE-B09 re-run of the FE-B00 set. Do not run `npm audit fix`.

A runnable check is not a passing check. Report pre-existing failures accurately. Never claim a check passed without executing it.

## 9. FE-DEC-003 — CI tooling remediation

**Status:** Completed

**Depends on:** this approved plan. Blocks FE-B00.

**Goal:** Restore the missing verification scripts and engine declarations so the documented CI sequence can run. Keep this as a separately reviewable changeset. This plan-writing phase does not perform these edits.

**Re-verify before editing:**

- `mobile-app/package.json`
- `.github/workflows/mobile-app.yml`
- `mobile-app/.nvmrc`
- `mobile-app/package-lock.json`
- Local `node -v` and `npm -v`
- Intended pins: `engines.node` = `24.22.1`, `engines.npm` = `11.19.1`, matching `.nvmrc`, the local toolchain, and the npm bundled with Node 24.22.1
- Escalate if those values conflict

**Authorized edits, preferably manifest-only:**

- `mobile-app/package.json`: add `engines.node` and `engines.npm`; add `"typecheck": "tsc --noEmit"`; add `"lint:ci": "node scripts/check-lint-baseline.mjs"`
- Preserve all other scripts, including dangling `reset-project`
- If lockfile root metadata must record `engines`, update only that metadata and confirm no resolved version, integrity, or dependency-graph change
- Do not change `.nvmrc`, workflow YAML, dependencies, the lint baseline, or application source

**Verification:**

- Confirm `npm run typecheck` invokes `tsc --noEmit`
- Confirm `npm run lint:ci` invokes the existing baseline script
- Confirm engine values equal `.nvmrc` and local `npm -v`
- Run CI-equivalent safe checks: typecheck, hardening, i18n, lint baseline, `npm audit --json`
- Do not run `npm audit fix`, `npm ci` unless needed to validate `--engine-strict` against already locked dependencies, remote workflows, or EAS

**Expected remaining failures, reported accurately:**

- Lint baseline mismatch ISSUE-031, including ThemedText conditional hook ISSUE-033
- npm audit advisories ISSUE-032
- A runnable pipeline is not a passing pipeline

**Known-issues:** update ISSUE-030 in `docs/maintenance/known-issues.md` with actual evidence and preserve history. That update belongs to the CI remediation changeset, not to write-plan.

**Risks:** pinning engines that conflict with `.nvmrc` or the workflow; lockfile dependency drift; treating audit or lint failure as something to fix inside this changeset; starting FE-B00 before maintainer acceptance.

**Acceptance:** scripts and engines restored; no app, dependency, or CI-requirement change. Maintainer acceptance happened when the CI commit was made and the maintainer ordered the remaining phases. That gate is closed. This tracker still does not authorize commits.

**Results (2026-12-17):** Completed. Maintainer acceptance of this changeset is recorded. The post-remediation baseline is section 10. FE-B01 is recorded in section 11.

Re-verification before editing agreed with the intended pins: `node -v` `v24.22.1`, `npm -v` `11.19.1`, bundled npm `11.19.1`, `.nvmrc` `24.22.1`. No pin conflict.

Edits: `mobile-app/package.json` only, plus the ISSUE-030 register update and this tracker. Added `engines.node` `24.22.1`, `engines.npm` `11.19.1`, `"typecheck": "tsc --noEmit"`, and `"lint:ci": "node scripts/check-lint-baseline.mjs"`. Other scripts, including `reset-project`, were kept. No dependency was added or upgraded.

`package-lock.json` was not changed. npm 11.19.1 `npm ci` validation compares package name and version, and the workflow reads `engines` from `package.json`, so the lockfile root did not have to record `engines`. `git diff -- mobile-app/package-lock.json` was empty. Resolved versions, integrity hashes, and the dependency graph are unchanged.

Commands from `mobile-app`:

| Command | Exit | Outcome |
| --- | --- | --- |
| `npm run typecheck` | 0 | Invoked `tsc --noEmit`. Succeeded. |
| `npm run lint:ci` | 1 | Invoked `node scripts/check-lint-baseline.mjs`. Summary: `eslint: 134 errors, 72 warnings, 6 suppressed`. Added: `src/components/ui/ThemedText.tsx` `react-hooks/rules-of-hooks` conditional `useNativeColors`; `src/providers/ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps` unnecessary `managerVersion`. No removed groups. Baseline was not rewritten. |
| `npm audit --json` | 1 | Counts: 2 critical, 15 high, 21 moderate, 0 low, 0 info, 38 total. One moderate more than the historical ISSUE-032 count of 37. `npm audit fix` was not run. |

`npm ci --engine-strict` was not run. `node_modules` was already present and the local engine checks matched. Remote workflows and EAS were not run. Hardening and i18n were not run in this phase; they remain for FE-B00. ISSUE-031, ISSUE-032, and ISSUE-033 stay deferred. A runnable pipeline is not a passing pipeline.

## 10. FE-B00 — Baseline verification

**Status:** Completed

**Depends on:** accepted CI remediation. Maintainer acceptance is recorded. FE-B01 has not started.

**Tasks:**

- Record branch, SHA, and `git status`
- Record Node, npm, and installed Expo, React Native, and TypeScript versions
- Run and archive actual outcomes for typecheck, hardening, the six omitted colocated tests, i18n, lint baseline diagnostics, npm audit, Android export, iOS export if it runs, and web export as a known limitation
- Record native availability: Android SDK and AVD present, whether a device is attached, and that iOS host verification is unavailable on this Windows host unless that fact has changed
- Capture lint diagnostic identities so later remaps can be compared one-to-one

**Affected files:** progress notes in this file only.

**Risks:** treating historical assessment output as current; treating lint or audit failure as a cleanup regression.

**Verification:** the command list in section 8, plus `npm audit --json` and web export. Record actual outcomes, including pre-existing failures, in this section when the batch runs.

**Acceptance:** current post-remediation baseline recorded with actual command outcomes, including pre-existing failures.

**Results (2026-12-17):** Completed. Commands ran from `mobile-app`. No application source, `package.json`, lockfile, CI, eslint baseline, or native config was changed. `npm audit fix`, `eslint` baseline `--write`, EAS, and remote workflows were not run. npm printed `Unknown env config "devdir"` on several commands; that warning did not change the exit codes below.

Expo SDK 57 docs (`https://docs.expo.dev/versions/v57.0.0/`) were read before interpreting versions. SDK 57.0.0 targets React Native 0.86, React 19.2.3, and Node.js 22.13.x minimum. Installed `expo` 57.0.15 and `react-native` 0.86.2 are on that line. Nothing was upgraded.

### Repository

- Branch: `refactor/codebase-standrization`.
- Commands started at `git rev-parse HEAD` = `963de4d3a9701810771bbe5726f8cb9663b8537c`.
- When this section was written, `git rev-parse HEAD` = `1c77f210efce67a46ec084567cdc450c8c580f3a` (`docs(audit): establish comprehensive engineering audit governance`). `git diff 963de4d3a9701810771bbe5726f8cb9663b8537c HEAD -- mobile-app` was empty, so the verified `mobile-app` tree is the same at both commits.
- `git status --short` when the commands started:

```
 M sync-service/docs/Synchronization-Service-Architecture.md
 M sync-service/docs/Tenant-Registry.md
 M sync-service/tests/LifecycleTestMatrix.md
?? sync-service/docs/maintenance/implementation-plan.md
```

- `git status --short` when this section was written. These sync-service paths were left untouched, including untracked `sync-service/docs/maintenance/implementation-plan.md`. Concurrent sync-service edits appeared while the mobile checks ran:

```
 M sync-service/docs/Synchronization-Service-Architecture.md
 M sync-service/docs/Tenant-Registry.md
 M sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/Ack/Orchestration/ICoreAckSyncOrchestrator.cs
 M sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/FilePhotoSyncStateStore.cs
 M sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/PersonPhotoSyncOrchestrator.cs
 M sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/SqlPersonPhotoReader.cs
 M sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/Pull/Orchestration/ICorePullSyncOrchestrator.cs
 M sync-service/tests/LifecycleTestMatrix.md
?? sync-service/docs/maintenance/implementation-plan.md
?? sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/Ack/Orchestration/CoreAckSyncResult.cs
?? sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/IPersonPhotoReader.cs
?? sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/IPersonPhotoSyncOrchestrator.cs
?? sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/IPhotoSyncStateStore.cs
?? sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/NoOpPersonPhotoSyncOrchestrator.cs
?? sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/Pull/Orchestration/CorePullSyncResult.cs
```

### Toolchain

| Check | Result |
| --- | --- |
| `node -v` | `v24.22.1` |
| `npm -v` | `11.19.1` |
| `expo` from `node_modules` | `57.0.15` |
| `react-native` from `node_modules` | `0.86.2` |
| `expo-router` from `node_modules` | `57.0.15` |
| `typescript` from `node_modules` | `6.0.3` |

### Commands

The six omitted tests used the hardening runner invocation from `mobile-app`: `npx --yes tsx --tsconfig tsconfig.json <file>`. They were not added to `scripts/run-hardening-tests.mts`.

| Command | Exit | Outcome |
| --- | --- | --- |
| `npm run typecheck` | 0 | Invoked `tsc --noEmit`. Succeeded. |
| `npm run test:hardening` | 0 | Printed `hardening: all mobile unit tests passed`. Also printed `[ClinicSync] Profile photo backfill stopped ApiError: timeout` before the pass line. The suite still exited 0. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/sync/offlineHelpers.test.ts` | 0 | Printed `networkError: all assertions passed`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/calendar/timedEventLayout/overlap.test.ts` | 0 | Printed `overlap.test.ts: all tests passed`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/scheduleEvents.test.ts` | 0 | Printed `scheduleEvents.test.ts: all tests passed`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/calendar/timedEventLayout/layoutTimedDayColumn.test.ts` | 0 | Printed `layoutTimedDayColumn.test.ts: all tests passed`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/monthViewLayout.test.ts` | 0 | Printed `monthViewLayout.test.ts: all tests passed`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/calendar/timedEventLayout/assignColumns.test.ts` | 0 | Printed `assignColumns.test.ts: all tests passed`. |
| `npm run i18n:check` | 0 | `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | 1 | Summary: `eslint: 134 errors, 72 warnings, 6 suppressed`. Baseline was not rewritten. |
| `npm audit --json` | 1 | Counts only: 0 info, 0 low, 21 moderate, 15 high, 2 critical, 38 total. `npm audit fix` was not run. |
| `npx expo export --platform android --output-dir artifacts/android-export` | 0 | JavaScript export, not a native build. Android Hermes bundle `_expo/static/js/android/entry-fe484f838dd94171bd2f0098abd43a45.hbc` (8.1MB), 3381 modules, under gitignored `artifacts/android-export`. |
| `npx expo export --platform ios --output-dir artifacts/ios-export` | 0 | JavaScript export ran on this Windows host. It is not a native iOS build. iOS Hermes bundle `_expo/static/js/ios/entry-ab4466a24ad2ac67b084abd9c08a4e96.hbc` (7.9MB), 3293 modules, under gitignored `artifacts/ios-export`. |
| `npx expo export --platform web --output-dir artifacts/web-export` | 1 | Re-run. Still failed. Not fixed. `react-native-pager-view` imports native-only `react-native/Libraries/Utilities/codegenNativeCommands` from `node_modules/react-native-pager-view/lib/commonjs/PagerViewNativeComponent.ts` during web static rendering (`PagerViewNativeComponent.ts` → `PagerView.js` → `index.js`). Bundling failed in `@expo/router-server` `render.js` (3114 modules). |

Lint groups that differ from `eslint-baseline.json`. There were no removed groups and no count-changed groups.

- Added: `src/components/ui/ThemedText.tsx` error `react-hooks/rules-of-hooks` x1. `React Hook "useNativeColors" is called conditionally. React Hooks must be called in the exact same order in every component render. Did you accidentally call a React Hook after an early return?` Logged at `src/components/ui/ThemedText.tsx:137:18`.
- Added: `src/providers/ClinicSessionProvider.tsx` warning `react-hooks/exhaustive-deps` x1. `React Hook useMemo has an unnecessary dependency: 'managerVersion'. Either exclude it or remove the dependency array.` Logged at `src/providers/ClinicSessionProvider.tsx:228:5`.

The lint script also printed diagnostics that already match the baseline. Those are not new groups. ISSUE-031, ISSUE-032, and ISSUE-033 stay deferred. A runnable pipeline is not a passing pipeline.

### Native availability

- Android SDK path: `C:\Users\User\AppData\Local\Android\Sdk` (`ANDROID_HOME`).
- `adb devices`: daemon started; no device attached.
- AVD `Medium_Phone_API_37.0` exists. The emulator was not started.
- `mobile-app/android` exists. `mobile-app/ios` does not exist.
- `xcodebuild` is not available. Native iOS compile cannot run on this Windows host. The iOS result above is a JavaScript export only.
- No native Android or iOS build was run.

Export, lint-report, and command-log files written by these checks are under gitignored `mobile-app/artifacts/`. They are not source changes.

## 11. FE-B01 — Documentation alignment

**Status:** Completed

**Depends on:** FE-B00.

**Tasks:**

- Replace the Expo starter `mobile-app/README.md` with current clinic-app setup and verification commands. Document `typecheck`, `lint:ci`, hardening, i18n, and Android export. Do not restore `scripts/reset-project.js`. Do not change `LICENSE` (FE-DEC-013).
- Align `mobile-app/src/security/MODULE.md` with current file locations: device id in `mobile-app/src/helpers/auth/deviceId.ts`, refresh and restore in `mobile-app/src/helpers/auth/sessionRefresh.ts`, clinic switch and removal in `session/`, with security aliases retained. Do not move runtime modules in this batch.
- Align agent docs only where current-versus-target drift remains. `mobile-app/AGENTS.md` stays authoritative and keeps the Expo SDK 57 requirement. `mobile-app/CURSOR.md` stays the consolidated tool entry. Do not recreate `CLAUDE.md`.
- Note already-completed governance: `CLAUDE.md` is absent; `.editorconfig` exists.

**Out of scope:** application behavior, native config, and package scripts other than the later unused-code review of `reset-project`.

**Risks:** documenting a target layout as if it were already true; rewriting agent instructions in a way that weakens root or mobile cleanup restrictions.

**Verification:** documentation review; confirm no `src/` or config behavior change.

**Acceptance:** README and module docs describe the current app and approved ownership; no application or config changes.

**Results (2026-12-17):** Completed. Documentation only. FE-B02 has not started.

- Replaced the Expo starter `mobile-app/README.md` with the clinic app (device pairing, provider login, per-clinic WatermelonDB, mobile sync), setup (`npm ci`, `npm start`), and the FE-B00 verification commands and outcomes. Android and iOS are documented as the production targets. Web code is described as retained, with web export failing on the `react-native-pager-view` native-only import. Lint and audit are documented as expected failures on existing debt. The `reset-project` script is noted as pointing at missing `scripts/reset-project.js` and must not be run. That file was not restored. `LICENSE` and `package.json` were not changed.
- Aligned `mobile-app/src/security/MODULE.md` to current file locations. Device id implementation is `helpers/auth/deviceId.ts`; `security/pairing/pairingVault.ts` re-exports it. Refresh and restore implementation is `helpers/auth/sessionRefresh.ts`; `security/session/tokenRecycle.ts` re-exports it. Clinic switch and removal orchestration are `session/switchClinic.ts` and `session/removeClinic.ts`; `security/clinicSwitch/switchClinic.ts` is an alias of switch. Vault, gates, and biometrics stay under `security/`. Auth HTTP stays in `api/functions/auth.ts`. Storage-key and token-lifetime statements were preserved. No runtime module was moved.
- `mobile-app/AGENTS.md` and `mobile-app/CURSOR.md` already match the approved architecture, coding standards, and project structure. AGENTS.md remains authoritative and keeps the Expo SDK 57 versioned-docs requirement. CURSOR.md remains the consolidated tool entry. Neither file was changed. `CLAUDE.md` is absent. `.editorconfig` exists. `CLAUDE.md` was not recreated.
- No application source, `package.json`, lockfile, `app.json`, `eas.json`, eslint, workflow, schema, or native config edits.

Verification was a documentation review against the current files and the recorded FE-B00 baseline. Typecheck, hardening, lint, audit, and exports were not re-run. This phase does not change application or config behavior.

## 12. FE-B02 — Naming, formatting, and import consistency

**Status:** Completed

**Depends on:** FE-B01.

**Safe work:**

- Convert these cross-module relative type imports to `@/`:
  - `mobile-app/src/helpers/auth/pairPayload.ts`
  - `mobile-app/src/helpers/auth/sessionUser.ts`
  - `mobile-app/src/helpers/auth/sessionUser.test.ts`
  - `mobile-app/src/helpers/auth/refreshFailure.test.ts`
  - `mobile-app/src/constants/multiClinicFlags.test.ts` currently imports `../constants/multiClinicFlags`; switch to `./multiClinicFlags` after confirming the hardening runner still resolves it
- Keep sibling `./` imports, `api/functions` parent `../httpClient` imports, `global.css`, and asset `require()` paths
- Align `components/ui` internal sibling imports to direct relative `./` paths, matching coding standards. Leave external `@/components/ui` barrel imports unchanged
- Leave formatting as-is: scanned sources already use 2-space indent, final newlines, and no trailing whitespace. No Prettier, no mass format, no Tailwind class sorting
- Do not rename route files, platform files, models, schema, migrations, assets, or native modules
- Do not mass-rename handlers or public callback props (FE-039)
- Do not rename `DetailsHero.tsx`, `PatientFormField.tsx`, or `PatientFormFocusContext.tsx` solely to match one export; those files have multiple primary exports
- Keep camelCase helper files that live beside components, such as `entityListPerformance.ts` and schedule geometry helpers

**Risks:** test import resolution; accidental public export changes; lint identity drift if files move. This batch must not move files.

**Verification:** typecheck, hardening including auth helper tests, lint diagnostic comparison, Android export. Use section 8.

**Acceptance:** import style matches FE-DEC-014; behavior, routes, and platform resolution unchanged.

**Results (2026-12-17):** Completed. Import specifiers only. FE-B03 has not started. `InlineSelect.tsx` still imports the `@/components/ui` barrel. `components/ui/index.ts` public exports are unchanged. No files were renamed or moved. No Prettier pass, Tailwind class sort, barrel edit, unused-code deletion, route extraction, security move, or dependency change.

Compared with FE-B00 section 10: typecheck, hardening, and i18n still exit 0. `lint:ci` still exits 1 with `eslint: 134 errors, 72 warnings, 6 suppressed`. The only added groups are still `src/components/ui/ThemedText.tsx` `react-hooks/rules-of-hooks` and `src/providers/ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps` unnecessary `managerVersion`. No removed groups and no count changes. The baseline was not rewritten. Those two groups were not fixed. Android JS export still exits 0, still 3381 modules, still 8.1MB. The Hermes filename hash changed from `entry-fe484f838dd94171bd2f0098abd43a45.hbc` to `entry-e83f640fb8775f0320be422b02d2d5b0.hbc` because import specifier strings changed. This is not a native build. iOS and web exports were not re-run. Web remains the known `react-native-pager-view` failure from FE-B00.

The six omitted colocated tests were not re-run. None of them import the modules whose specifiers changed. `sessionUser.test.ts`, `refreshFailure.test.ts`, `multiClinicFlags.test.ts`, and `pairPayload.test.ts` ran inside hardening and printed their pass lines. `./multiClinicFlags` resolved under that runner, so that test was not switched to `@/`.

Commands from `mobile-app`:

| Command | Exit | Outcome |
| --- | --- | --- |
| `npm run typecheck` | 0 | Invoked `tsc --noEmit`. Succeeded. |
| `npm run test:hardening` | 0 | Printed `hardening: all mobile unit tests passed`, including `pairPayload`, `sessionUser`, `refreshFailure`, and `multiClinicFlags`. Also printed `[ClinicSync] Profile photo backfill stopped ApiError: timeout` before the pass line, as in FE-B00. The suite still exited 0. |
| `npm run i18n:check` | 0 | `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | 1 | Same summary and the same two added groups as FE-B00. No new diagnostic. `check-lint-baseline.mjs --write` was not run. |
| `npx expo export --platform android --output-dir artifacts/android-export` | 0 | JavaScript export, not a native build. Android Hermes bundle `_expo/static/js/android/entry-e83f640fb8775f0320be422b02d2d5b0.hbc` (8.1MB), 3381 modules, under gitignored `artifacts/android-export`. |

Files whose import specifiers changed:

- `mobile-app/src/helpers/auth/pairPayload.ts` — type-only `../../types/auth/*` to `@/types/auth/*`. Sibling `./customerId` kept.
- `mobile-app/src/helpers/auth/sessionUser.ts` — type-only `../../types/auth/authUser` to `@/types/auth/authUser`.
- `mobile-app/src/helpers/auth/sessionUser.test.ts` — same type-only alias. Sibling `./sessionUser` kept.
- `mobile-app/src/helpers/auth/refreshFailure.test.ts` — value import `../../types/api/apiError` to `@/types/api/apiError`. Sibling `./refreshFailure` kept.
- `mobile-app/src/constants/multiClinicFlags.test.ts` — `../constants/multiClinicFlags` to `./multiClinicFlags`.
- `mobile-app/src/components/ui/ScrollToTopButton.tsx`, `SearchToggle.tsx`, `SearchHighlightText.tsx`, `Snackbar.tsx`, `EmptyState.tsx`, `KpiCard.tsx`, `MetricColumn.tsx`, `DetailsSection.tsx`, `DetailsActionBar.tsx`, and `DetailsHero.tsx` — internal `@/components/ui/<File>` sibling imports changed to `./<File>`. Mixed `type` imports stayed type-only. Cross-module `@/` imports in those files were left as-is.

`git diff` for these files is specifier-only. No route, schema, native, package, or lockfile drift from this phase. Pre-existing FE-B01 documentation edits in `mobile-app/README.md` and `mobile-app/src/security/MODULE.md` were left untouched.

## 13. FE-B03 — Barrel cycles and type ownership

**Status:** Completed

**Depends on:** FE-B02.

Break into independently verifiable subtasks. Verify each subtask before starting the next.

### FE-B03.1 UI barrel cycle

**Status:** Completed

- Change `mobile-app/src/components/ui/InlineSelect.tsx` from `@/components/ui` to direct sibling imports of `Button`, `ColorSwatch`, `ThemedIcon`, `ThemedText`, and `DropdownOption`
- Keep `mobile-app/src/components/ui/index.ts` public exports unchanged

### FE-B03.2 Schedule cache type ownership

**Status:** Completed

- Point cache-type imports at the existing owner `mobile-app/src/helpers/schedule/scheduleAppointmentPreview.ts`
- Required: `mobile-app/src/helpers/schedule/scheduleEvents.ts`
- Align month-view type imports that currently read the hook re-export:
  - `mobile-app/src/components/schedule/monthView/MonthPager.tsx`
  - `mobile-app/src/components/schedule/monthView/MonthWeekPager.tsx`
  - `mobile-app/src/components/schedule/monthView/MonthGrid.tsx`
  - `mobile-app/src/components/schedule/monthView/MonthWeekStrip.tsx`
- Keep hook re-exports so any remaining caller stays valid
- Do not create a new `types/schedule` cache module

### FE-B03.3 Feature barrel cycle

**Status:** Completed

- Break the add-appointment / add-patient cycle with direct module imports:
  - `mobile-app/src/components/schedule/addAppointment/AddAppointmentPatientStep.tsx`: `PatientCard` from `@/components/patients/PatientCard`
  - `mobile-app/src/components/patients/addPatient/AddPatientAppointmentStep.tsx`: `AddAppointmentDetailsStep` from `@/components/schedule/addAppointment/AddAppointmentDetailsStep`
- Keep feature barrel public exports
- This changes module evaluation order. Verify TypeScript, Android export, and sheet composition. If initialization equivalence cannot be established, revert this subtask and defer it

**Leave unchanged:** auth, session, API, and database runtime cycles; Watermelon relation type cycles; public feature-to-`@/components/ui` imports.

**Risks:** initialization-order changes in FE-B03.3; broken schedule cache types if the owner module is bypassed with a new types module; public export drift.

**Verification:** typecheck, schedule tests including `mobile-app/src/helpers/schedule/scheduleEvents.test.ts`, hardening, lint comparison, Android export. Use section 8.

**Acceptance:** structural cycles removed or explicitly deferred; public exports, platform resolution, and initialization behavior preserved.

**Results (2026-12-17):** Completed. FE-B03.1, FE-B03.2, and FE-B03.3 are kept. No subtask was deferred. FE-B04 has not started. Nothing was committed, pushed, merged, or deployed. `eslint-baseline.json` was not rewritten. No new types module was created. Hook runtime, effects, and `EMPTY_*` constants were not changed. Public barrel export lists were not changed. `README.md` and `src/security/MODULE.md` were not edited in this phase.

Expo SDK 57 docs (`https://docs.expo.dev/versions/v57.0.0/`) were read before editing. Installed `expo` 57.0.15 and `react-native` 0.86.2 match that line. Nothing was upgraded.

FE-B03.1: `InlineSelect.tsx` no longer imports `@/components/ui`. It imports `Button`, `ColorSwatch`, `ThemedIcon`, and `ThemedText` from sibling files. `DropdownOption` is a type-only import from `./Dropdown`. `ThemedIconProps` is a type-only import from `./ThemedIcon`. `components/ui/index.ts` is unchanged.

FE-B03.2: `MonthAppointmentsCache` and `MonthEventsByDay` in `scheduleEvents.ts`, `MonthPager.tsx`, `MonthWeekPager.tsx`, `MonthGrid.tsx`, and `MonthWeekStrip.tsx` are type-only imports from `scheduleAppointmentPreview.ts`, which already defines both types. `useMonthAppointmentsCache.ts` still re-exports those types. `prefetchScheduleAppointments.ts` and `useWeekAppointmentsCache.ts` already imported the owner and were left unchanged.

FE-B03.3: `AddAppointmentPatientStep.tsx` imports `PatientCard` from `@/components/patients/PatientCard`. `AddPatientAppointmentStep.tsx` imports `AddAppointmentDetailsStep` from `@/components/schedule/addAppointment/AddAppointmentDetailsStep`. TypeScript resolution maps each direct import and the previous barrel re-export to the same file:

- `@/components/patients/PatientCard` and `components/patients/index.ts` `export { PatientCard } from "./PatientCard"` both resolve to `src/components/patients/PatientCard.tsx`.
- `@/components/schedule/addAppointment/AddAppointmentDetailsStep` and `components/schedule/addAppointment/index.ts` `export { AddAppointmentDetailsStep } from "./AddAppointmentDetailsStep"` both resolve to `src/components/schedule/addAppointment/AddAppointmentDetailsStep.tsx`.

Sheet JSX, props, and effects were not edited. `AddAppointmentSheet.tsx` still renders `AddAppointmentPatientStep` and `AddAppointmentDetailsStep` from relative imports. `AddPatientSheet.tsx` still renders `AddPatientAppointmentStep`, which still renders `AddAppointmentDetailsStep` with the same props. Those two component bindings are the same memoized exports the barrels re-export. This subtask was not reverted.

Android export reported 3378 modules, three fewer than FE-B02's 3381. The patients feature barrel is no longer imported. It was the only importer of `src/components/patients/patientDetails/index.ts` and `src/components/patients/PatientsListHeader.tsx`. Those three modules account for the count. Routes still import the live patient screens by direct path. `PatientsListHeader.tsx` remains in source; FE-B08 still owns any later removal. The previous export directory was overwritten, so this is an import-graph account of the count, not a bundle file diff. `_layout.tsx` still imports the add-appointment barrel and the add-patient barrel.

Commands from `mobile-app`:

| Command | Exit | Outcome |
| --- | --- | --- |
| `npm run typecheck` | 0 | Invoked `tsc --noEmit`. Succeeded. |
| `npm run test:hardening` | 0 | Printed `hardening: all mobile unit tests passed`. Also printed `[ClinicSync] Profile photo backfill stopped ApiError: timeout` before the pass line, as in FE-B00 and FE-B02. The suite still exited 0. |
| `npm run i18n:check` | 0 | `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/scheduleEvents.test.ts` | 0 | Printed `scheduleEvents.test.ts: all tests passed`. This test is not in the hardening list. |
| `npm run lint:ci` | 1 | Summary: `eslint: 134 errors, 72 warnings, 6 suppressed`. Added groups are still only `src/components/ui/ThemedText.tsx` `react-hooks/rules-of-hooks` and `src/providers/ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps` unnecessary `managerVersion`. No removed groups and no count changes. No edited line became a new diagnostic source line. Baseline was not rewritten. |
| `npx expo export --platform android --output-dir artifacts/android-export` | 0 | JavaScript export, not a native build. Android Hermes bundle `_expo/static/js/android/entry-e24b34c3023e90061fc9d43ddfb847eb.hbc` (8.1MB), 3378 modules, under gitignored `artifacts/android-export`. Web export was not re-run. |

`git diff` for the eight source files is specifier-only. Pre-existing FE-B01 and FE-B02 edits in `README.md`, `src/security/MODULE.md`, and the earlier import-specifier files were left in place. Auth, session, API, and database cycles, dynamic `import()` cycle breakers, Watermelon model relation imports, public `@/components/ui` imports from feature screens, schema, routes, and native config were not changed.

## 14. FE-B04 — Shared UI organization

**Status:** Completed for the safe rename; Deferred for the wrapper

**Depends on:** FE-B03.

### FE-B04.1 Inventory and low-risk naming

**Status:** Completed

- Confirm shared primitives remain in `components/ui`, lists in `components/list`, search in `components/search`
- Do not relocate `EventRail`, `SearchToggle`, `KpiCard`, or auth chrome solely by visual similarity
- Rename the layout wrapper symbol in `mobile-app/src/components/schedule/ScheduleScreen.tsx` to `ScheduleScreenLayout`
- Update the only importer `mobile-app/src/components/schedule/ScheduleCalendarViews.tsx`
- Update the comment in `mobile-app/src/helpers/schedule/monthViewLayout.ts`
- Do not rename the schedule route path or the route default export in `mobile-app/src/app/(tabs)/schedule/index.tsx`
- Remap lint identities only if this rename changes diagnostic identity, with one-to-one correspondence

### FE-B04.2 Clinical tab wrapper

**Status:** Deferred

iOS runtime visual evidence is unavailable on this Windows host, and FE-DEC-006 requires visual and lifecycle evidence on both production platforms. The patients, payments, and recalls route files were left unchanged. Settings and the schedule route were left unchanged. No shared clinical tab wrapper was extracted.

- Patients, payments, and recalls currently repeat the same `ThemedView` wrapper: `edges={["left","right"]}`, `inset="compact"`, `padBottom={false}`, `scroll={false}`, `variant="screen"`, `style={{ paddingTop: insets.top }}`, web `getWebTabBarInset`
- Current route files:
  - `mobile-app/src/app/(tabs)/patients.tsx`
  - `mobile-app/src/app/(tabs)/payments.tsx`
  - `mobile-app/src/app/(tabs)/recalls.tsx`
- FE-DEC-006 allows a shared wrapper only with visual and lifecycle evidence
- Settings and schedule must stay on their current layouts
- If Android emulator or runtime visual comparison and iOS evidence cannot both be established, defer extraction and leave the three route files unchanged
- If evidence is available, extract a shared wrapper that preserves hook order, `useStableSafeAreaInsets`, first-paint insets, and the exact `ThemedView` props, then compare patients, payments, and recalls layout on Android runtime and defer if iOS visual equivalence cannot be shown

**Risks:** safe-area and tab-inset regressions; hook-order changes; web tab inset behavior.

**Verification:** section 8. FE-B04.2 also requires Android runtime visual comparison before any extraction is kept. iOS visual evidence is mandatory for a completed extraction. Absence of either is a deferral, not a pass.

**Acceptance:** shared UI ownership documented and applied only where equivalence is shown; otherwise deferred with current layout preserved.

**Results (2026-12-17):** FE-B04.1 completed. FE-B04.2 deferred. FE-B05 has not started. Nothing was committed, pushed, merged, or deployed. `eslint-baseline.json` was not rewritten. The two pre-existing lint groups were not fixed. Web export was not re-run.

Expo SDK 57 docs (`https://docs.expo.dev/versions/v57.0.0/`) were read before editing. Installed `expo` `~57.0.15` and `react-native` `0.86.2` match that line. Nothing was upgraded.

FE-B04.1: The layout wrapper function and props type in `src/components/schedule/ScheduleScreen.tsx` are `ScheduleScreenLayout` and `ScheduleScreenLayoutProps`. The file path is still `ScheduleScreen.tsx`. `ThemedView` props, insets, edges, and styles inside the wrapper are unchanged. `monthViewScreenBottomPadding` behavior is unchanged; only its comment now names `ScheduleScreenLayout`. The only runtime importer, `src/components/schedule/ScheduleCalendarViews.tsx`, imports and renders `ScheduleScreenLayout`. The schedule route path and the default export function in `src/app/(tabs)/schedule/index.tsx` remain `ScheduleScreen`.

Shared primitives remain in `components/ui`, lists in `components/list`, and search in `components/search`. `EventRail`, `SearchToggle`, `KpiCard`, `MetricColumn`, and auth chrome were not moved.

FE-B04.2: Deferred. iOS runtime visual evidence is unavailable on this Windows host, and FE-DEC-006 requires visual and lifecycle evidence on both production platforms. No Android emulator or runtime visual comparison was run. No shared clinical tab wrapper was extracted. These route files were not edited: `src/app/(tabs)/patients.tsx`, `src/app/(tabs)/payments.tsx`, `src/app/(tabs)/recalls.tsx`, `src/app/(tabs)/settings.tsx`, `src/app/(tabs)/schedule/index.tsx`, and `src/app/(tabs)/schedule/_layout.tsx`. `git diff` for those paths was empty.

The rename did not change a diagnostic source line. `ThemedText.tsx` `react-hooks/rules-of-hooks` is still logged at `src/components/ui/ThemedText.tsx:137:18`. `ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps` unnecessary `managerVersion` is still logged at `src/providers/ClinicSessionProvider.tsx:228:5`. No edited file produced a lint diagnostic. There is no new group, no removed group, and no count change, so the baseline was not remapped.

Commands from `mobile-app`:

| Command | Exit | Outcome |
| --- | --- | --- |
| `npm run typecheck` | 0 | Invoked `tsc --noEmit`. Succeeded. |
| `npm run test:hardening` | 0 | Printed `hardening: all mobile unit tests passed`. Also printed `[ClinicSync] Profile photo backfill stopped ApiError: timeout` before the pass line, as in FE-B00, FE-B02, and FE-B03. The suite still exited 0. |
| `npm run i18n:check` | 0 | `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | 1 | Summary: `eslint: 134 errors, 72 warnings, 6 suppressed`. Added groups are still only `src/components/ui/ThemedText.tsx` `react-hooks/rules-of-hooks` and `src/providers/ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps` unnecessary `managerVersion`. No removed groups and no count changes. Baseline was not rewritten. |
| `npx expo export --platform android --output-dir artifacts/android-export` | 0 | JavaScript export, not a native build. Android Hermes bundle `_expo/static/js/android/entry-2485cbc5e114f7e64d918d6fae52b7bd.hbc` (8.1MB), 3378 modules, under gitignored `artifacts/android-export`. Module count matches FE-B03. The filename hash changed because the wrapper symbol name changed. Web export was not re-run. |

`monthViewLayout.test.ts` was not re-run. The padding function body was not changed. iOS JS export, native Android compile, and the emulator were not run. npm printed `Unknown env config "devdir"` on these commands; that warning did not change the exit codes above.

## 15. FE-B05 — Auth and startup route extraction

**Status:** Deferred

**Depends on:** FE-B04.

**Default disposition:** defer extraction. Recorded Deferred on 2026-12-17. iOS lifecycle/runtime evidence is unavailable on this Windows host, so splash timing, biometric unlock, pairing params, session restore, and navigation redirects cannot be shown equivalent. Routes stay in place.

FE-DEC-005 allows extraction only with lifecycle and navigation equivalence. `components/auth` does not exist. Route files currently own flow logic:

- `mobile-app/src/app/index.tsx` — startup restore, splash, and sync machine (512 lines at planning time)
- `mobile-app/src/app/(auth)/login.tsx` — `intro` / `customerId` parsing and splash intro
- `mobile-app/src/app/(auth)/onboarding.tsx` — splash intro and `from=onboarding` navigation
- `mobile-app/src/app/(auth)/qr-scanner.tsx` — pairing, add-clinic mode, camera, login handoff

**Plan:**

- Keep route paths, params, default exports, `(auth)/_layout.tsx` options (`animation: "none"`, `freezeOnBlur: false`, `presentation: "transparentModal"`), and AuthGate redirects
- Do not extract hooks mechanically
- Extraction is high-risk for splash timing, biometric unlock, pairing, session restoration, and initialization order
- Execute extraction only if isolated Android runtime evidence can cover startup, login intro, onboarding-to-QR, pairing params, and restore redirects, and iOS lifecycle equivalence can also be established
- On this host, iOS runtime is unavailable. Default disposition: defer FE-B05 extraction, leave route files in place, and record the deferral in this section
- If a later isolated device session becomes available during execution, extract one screen at a time into `components/auth` or `components/app` for startup, leaving thin route wrappers that preserve param parsing

**Risks:** splash timing, biometric unlock, pairing handoff, session restoration, and initialization order. A typecheck or export success does not establish lifecycle equivalence.

**Verification:** if extraction is attempted, section 8 plus Android runtime evidence for the flows listed above, and iOS lifecycle equivalence. Without that evidence, do not extract.

**Acceptance:** either extracted screens with navigation and lifecycle evidence, or explicit deferral with routes unchanged.

**Results (2026-12-17):** Deferred. No application source was changed. `components/auth` was not created. Nothing was committed, pushed, merged, or deployed. The verification suite was not run; this is a documentation-only deferral. `eslint-baseline.json` was not rewritten. FE-B06 remains Pending and has not started.

iOS lifecycle/runtime evidence is unavailable. This host is Windows. `mobile-app/ios` is absent and there is no iOS runtime. Android emulator visual evidence alone does not satisfy FE-DEC-005. Splash timing, biometric unlock, pairing params, session restore, and navigation redirects cannot be shown equivalent, so extraction was not performed. Routes stay in place.

Route ownership confirmed and left unchanged:

- `mobile-app/src/app/index.tsx` — startup machine: session restore, splash timing, biometric unlock, pairing reconciliation, and navigation redirects
- `mobile-app/src/app/(auth)/login.tsx` — `intro` and `customerId` parsing, and splash intro
- `mobile-app/src/app/(auth)/onboarding.tsx` — splash intro and navigation to `/(auth)/qr-scanner` with `from=onboarding`
- `mobile-app/src/app/(auth)/qr-scanner.tsx` — pairing, camera, `from` / `mode` params, and login handoff

Also left unchanged: `mobile-app/src/app/(auth)/_layout.tsx`, `mobile-app/src/app/_layout.tsx`, files under `mobile-app/src/hooks/auth`, and `mobile-app/src/components/app/LoginForm.tsx`.

## 16. FE-B06 — Security and session ownership alignment

**Status:** Mapping completed, relocation deferred

**Depends on:** FE-B05.

Architecture FE-DEC-015 requires a file-level mapping before any move, and forbids redesign of auth cycles, token handling, storage formats, tenant binding, and startup order.

Overall FE-B06 status: mapping completed, relocation deferred. FE-B06.1 is Completed. FE-B06.2 is Deferred. FE-B07 remains Pending and has not started.

### FE-B06.1 Mapping

**Status:** Completed

Recorded 2026-12-17 from a search of `mobile-app/src`. No runtime file was edited. `mobile-app/src/security/MODULE.md` already matches these locations, so it was not rewritten.

Search confirmed the planning inventory. No listed fact was disproved:

- `helpers/auth/deviceId.ts` owns device identity. `security/pairing/pairingVault.ts` re-exports `clearDeviceId`, `getDeviceInfo`, and `getOrCreateDeviceId`. Live callers import the helper.
- `helpers/auth/sessionRefresh.ts` owns recycle and restore (`recycleTokens`, `restoreSavedSession`, `isRecyclingTokens`). `security/session/tokenRecycle.ts` re-exports those three functions. Live callers import the helper.
- `session/switchClinic.ts` and `session/removeClinic.ts` own clinic switch and removal. `security/clinicSwitch/switchClinic.ts` is an alias of `session/switchClinic.ts` and has no live importer. `security/index.ts` re-exports switch and removal from `session/` directly.
- Vault, gates, and biometrics already live under `security/`.
- `@/security` is a compatibility barrel. Runtime imports of pairing, vault, recycle, and switch do not go through it. The only runtime imports of the barrel are biometric calls from `mobile-app/src/app/index.tsx` (`loginWithBiometrics`, `unlockForOfflineEntry`), `mobile-app/src/hooks/auth/useLoginForm.ts` (`loginWithBiometrics`, `offerBiometricLogin`), and `mobile-app/src/components/settings/SettingsSecuritySection.tsx` (`authenticateDeviceOwner`, `canOfferBiometricLock`).

Paths in the table are under `mobile-app/`. Approved owners are the FE-DEC-015 targets in `mobile-app/docs/engineering/architecture.md` section 4. Relocation class `Deferred` means the current file is not that target and was left in place. `Stay` means the file is already at the approved owner and was left in place. `Keep alias` means the re-export stays.

| Current path | Responsibility | Approved owner | Relocation class | Live import surface |
| --- | --- | --- | --- | --- |
| `src/helpers/auth/deviceId.ts` | Device identity. SecureStore key `device_id`. Exports `getDeviceInfo`, `getOrCreateDeviceId`, `clearDeviceId`. | `security/pairing/` | Deferred | Static: `src/app/(auth)/qr-scanner.tsx`, `src/hooks/auth/useLoginMutation.ts`, `src/api/functions/auth.ts`, `src/session/switchClinic.ts`, `src/session/removeClinic.ts`, `src/helpers/sync/clearApplicationData.ts`. Re-export only: `src/security/pairing/pairingVault.ts`, consumed by `src/security/index.ts`. |
| `src/security/pairing/pairingVault.ts` | Re-exports the device-id helpers. `getPairedCustomerId` reads the session snapshot. `setPairedCustomerId` is re-exported from `sessionVault`. | `security/pairing/` | Stay | `src/security/index.ts` only. No other importer of `getPairedCustomerId`. |
| `src/helpers/auth/sessionRefresh.ts` | Refresh and restore. Module singletons `recyclePromise` and `unlockPromise`. Statically imports `refreshSession` from auth HTTP. Dynamically imports `session/deviceLogout`. | `session/` (restoration and refresh orchestration) | Deferred | Static: `src/app/index.tsx` (`restoreSavedSession`), `src/services/tokenRefresh.ts` (`recycleTokens`), `src/session/switchClinic.ts` (`isRecyclingTokens`, `recycleTokens`), `src/security/biometric/biometricLogin.ts` (`restoreSavedSession`), `src/helpers/api/httpClientInterceptors.ts` (`recycleTokens`). Dynamic: `src/api/functions/auth.ts` (`restoreSavedSession`). Re-export only: `src/security/session/tokenRecycle.ts`, consumed by `src/security/index.ts`. |
| `src/security/session/tokenRecycle.ts` | Re-exports `isRecyclingTokens`, `recycleTokens`, and `restoreSavedSession`. | Keep the `security/session/` alias. The implementation owner is `session/`. | Keep alias | `src/security/index.ts` only. |
| `src/helpers/auth/auth.ts` (`persistSession`) | Session persist: write lock, credential commit, and clinic refresh handoff. The same file also holds auth payload mappers. Dynamically imports both refresh vaults and `database/ClinicRegistry`. | `session/` for `persistSession`. Mappers stay in this helper file. The file was not split. | Deferred | Static: `src/api/functions/auth.ts`, `src/session/switchClinic.ts`. |
| `src/helpers/auth/sessionLock.ts` | Process-local session write lock. Module singleton `tail`. | Not separately assigned. Stays in `helpers/auth/` with `persistSession`. | Stay | `src/helpers/auth/auth.ts`, `src/security/session/sessionVault.ts`, `src/session/deviceLogout.ts`. |
| `src/session/switchClinic.ts` | Clinic switch orchestration. `switchClinic`, `activateClinicFromStoredRefresh`. | `session/` | Stay | `src/hooks/auth/useSwitchClinicMutation.ts`, `src/session/removeClinic.ts` (`activateClinicFromStoredRefresh`), `src/security/index.ts`. The clinicSwitch alias re-exports it and has no further importer. |
| `src/session/removeClinic.ts` | Clinic removal orchestration. Dynamically imports `sessionVault` and `@/stores`. | `session/` | Stay | `src/hooks/auth/useRemoveClinicMutation.ts`, `src/components/settings/SettingsAccountSection.tsx` (`RemoveClinicError`), `src/app/index.tsx` (dynamic `resumePendingClinicRemovals`), `src/security/index.ts`. |
| `src/security/clinicSwitch/switchClinic.ts` | Alias of `session/switchClinic.ts` (`ClinicSwitchError`, `switchClinic`, `activateClinicFromStoredRefresh`, `SwitchClinicOptions`). | Keep the alias. | Keep alias | No live importer. `src/security/index.ts` imports `@/session/switchClinic` directly. |
| `src/session/deviceLogout.ts` | Logout completion and resume (`completeDeviceLogout`, `resumePendingDeviceLogout`). | `session/` | Stay | Dynamic: `src/api/functions/auth.ts` (`completeDeviceLogout`), `src/app/index.tsx` and `src/helpers/auth/sessionRefresh.ts` (`resumePendingDeviceLogout`). |
| `src/session/deviceLogoutCore.ts` | Credential-write gate (`canCommitCredentialWrite`, `commitCredentialWrite`, `CredentialWriteRejectedError`). | `session/` | Stay | `src/session/deviceLogout.ts`, `src/session/switchClinic.ts`, `src/helpers/auth/auth.ts`, `src/helpers/auth/sessionRefresh.ts`, `src/api/functions/auth.ts`, `src/security/session/sessionVault.ts`, `src/security/vault/refreshTokenVault.ts`, `src/security/vault/clinicRefreshTokenVault.ts`. |
| `src/session/clearUserRuntimeState.ts` | Clears in-memory UI and query caches after logout. | `session/` | Stay | `src/session/deviceLogout.ts` only. |
| `src/security/vault/secureStorage.ts` | SecureStore `getItem` / `setItem` wrapper. | `security/vault/` | Stay | `src/helpers/auth/deviceId.ts`, both token vaults, `src/security/session/logoutPending.ts`, `src/stores/authStore.ts`, preference and sync-status stores, `src/database/ClinicRegistry.ts`, `src/database/clinicSqliteFiles.ts`, `src/database/sqlcipher/clinicSqliteKey.ts`, `src/security/index.ts`. |
| `src/security/vault/refreshTokenVault.ts` | Active-clinic refresh token. Key `auth.refreshToken.v1`. | `security/vault/` | Stay | Static: `src/security/session/sessionVault.ts`, `src/session/deviceLogout.ts`, `src/helpers/auth/offlineEntry.ts`, `src/helpers/auth/sessionRefresh.ts`, `src/security/index.ts`. Dynamic: `src/helpers/auth/auth.ts` (`persistRefreshTokenSecurely`). |
| `src/security/vault/clinicRefreshTokenVault.ts` | Per-clinic refresh token. Prefix `auth.refreshToken.clinic.v1.`. | `security/vault/` | Stay | Static: `src/session/switchClinic.ts`, `src/session/removeClinic.ts`, `src/session/deviceLogout.ts`, `src/components/settings/SettingsProfileCard.tsx`, `src/helpers/sync/clearApplicationData.ts`. Dynamic: `src/helpers/auth/auth.ts`, `src/api/functions/auth.ts`. |
| `src/security/session/sessionVault.ts` | Session vault facade over the Zustand auth store. Access token stays in memory. | `security/session/` (token protection) | Stay | Static: `src/security/pairing/pairingVault.ts`, `src/helpers/auth/sessionRefresh.ts`, `src/helpers/auth/offlineEntry.ts`, `src/session/deviceLogout.ts` (`clearSessionWithinLock`), `src/security/index.ts`. Dynamic: `src/app/index.tsx`, `src/helpers/auth/reconcilePairedClinicBinding.ts`, `src/helpers/sync/clearApplicationData.ts`, `src/session/removeClinic.ts`. |
| `src/security/session/logoutPending.ts` | Logout-pending flag. Key `auth.logoutPending.v1`. | `security/session/` | Stay | Static: `src/session/deviceLogout.ts`. Dynamic: `src/api/functions/auth.ts` (`isLogoutPending`). |
| `src/security/session/revokeRefreshToken.ts` | Best-effort refresh revoke. | `security/session/` | Stay | Static: `src/security/session/sessionVault.ts`, `src/session/deviceLogout.ts`, `src/session/removeClinic.ts`, `src/helpers/auth/auth.ts`. Dynamic: `src/api/functions/auth.ts`. |
| `src/security/gates/authGate.ts` | Auth gate predicates for route protection. | `security/gates/` | Stay | `src/components/app/AuthGate.tsx`, `src/security/index.ts`. |
| `src/security/biometric/deviceAuth.ts` | Device-owner authentication and biometric availability. | `security/biometric/` | Stay | `src/components/app/AppLockOverlay.tsx`. Barrel: `src/components/settings/SettingsSecuritySection.tsx`. Also used by `biometricLogin.ts`. |
| `src/security/biometric/biometricLogin.ts` | Fingerprint sign-in and offline unlock. Calls `restoreSavedSession` from the helper. | `security/biometric/` | Stay | Barrel: `src/app/index.tsx`, `src/hooks/auth/useLoginForm.ts`. |
| `src/security/biometric/shouldLockSession.ts` | App-lock timeout policy. | `security/biometric/` | Stay | `src/hooks/auth/useAppLockOnResume.ts`, `src/stores/appLockStore.ts`, `src/components/settings/SettingsSecuritySection.tsx`, `src/helpers/sync/clearApplicationData.ts`, `src/security/index.ts`. |
| `src/security/rbac/authRole.ts` and `src/security/rbac/matchUiRole.ts` | UI role and sync-scope helpers. Presentation only. | `security/rbac/` | Stay | `src/security/index.ts` re-exports them. No other production importer. `authRole.test.ts` imports `matchUiRole`. |
| `src/security/index.ts` | Compatibility barrel. Re-exports gates, vault helpers, biometrics, the device-id and token-recycle aliases, clinic switch and removal from `session/`, RBAC helpers, and auth HTTP from `api/functions/auth.ts`. | Keep the barrel. | Keep alias | Barrel importers are only the three biometric call sites listed above. |
| `src/api/functions/auth.ts` | Auth HTTP. Dynamic cycle breakers into `sessionRefresh`, `deviceLogout`, `logoutPending`, the clinic refresh vault, and `revokeRefreshToken`. | `api/` | Stay | Direct: `src/helpers/auth/sessionRefresh.ts`, `src/session/switchClinic.ts`, `src/session/removeClinic.ts`, `src/security/index.ts`. Through `@/api`: `src/hooks/auth/useLoginMutation.ts` (`login`), `src/hooks/auth/usePairMutation.ts` (`pairDevice`), `src/hooks/auth/useClinicsList.ts` (`listClinics`), `src/hooks/auth/useStartupSessionCheck.ts` (`refreshSession`), `src/components/settings/SettingsAccountSection.tsx` (`logout`). |

React auth hooks already live in `hooks/auth`. Auth screens stay in the route files left in place by FE-B05. Neither set was relocated.

Protected keys, listed and not changed:

| Key | Defined in | Disposition |
| --- | --- | --- |
| `device_id` | `src/helpers/auth/deviceId.ts` (`DEVICE_ID_KEY`) | Unchanged |
| `auth.refreshToken.v1` | `src/security/vault/refreshTokenVault.ts` (`AUTH_REFRESH_TOKEN_KEY`) | Unchanged |
| `auth.refreshToken.clinic.v1.{customerId}` | `src/security/vault/clinicRefreshTokenVault.ts` (`CLINIC_REFRESH_PREFIX`) | Unchanged |
| `auth.store` | `src/constants/storage.ts` (`AUTH_STORE_KEY`) | Unchanged |
| `auth.logoutPending.v1` | `src/constants/storage.ts` (`LOGOUT_PENDING_KEY`), read by `src/security/session/logoutPending.ts` | Unchanged |
| `clinic.sqliteKey.v1` | `src/database/sqlcipher/sqliteKeyFormat.ts` (`CLINIC_SQLITE_KEY_STORAGE_KEY`) | Unchanged |

### FE-B06.2 Relocation

**Status:** Deferred

**Reason:** On this host, iOS runtime evidence is unavailable, and the auth/session graph uses dynamic `import()` cycle breakers and module-level singletons. Relocation of `deviceId`, `sessionRefresh`, `persistSession`, vault modules, or session orchestrators cannot be shown equivalent.

No files were moved. Dynamic `import()` calls were not converted to static imports. `@/security` re-exports were not removed. `security/clinicSwitch/switchClinic.ts` was not removed. SecureStore was not migrated (FE-DEC-012). Storage keys, token handling, tenant binding, and startup order were not changed.

Equivalence blockers found by search:

- `src/api/functions/auth.ts` dynamically imports `restoreSavedSession` from `src/helpers/auth/sessionRefresh.ts`, while `sessionRefresh.ts` statically imports `refreshSession` from `src/api/functions/auth.ts`.
- `sessionRefresh.ts` dynamically imports `resumePendingDeviceLogout` from `src/session/deviceLogout.ts`.
- `persistSession` in `src/helpers/auth/auth.ts` dynamically imports `src/security/vault/refreshTokenVault.ts` and `src/security/vault/clinicRefreshTokenVault.ts`.
- `src/api/functions/auth.ts` also dynamically imports `src/session/deviceLogout.ts`, `src/security/session/logoutPending.ts`, `src/security/vault/clinicRefreshTokenVault.ts`, and `src/security/session/revokeRefreshToken.ts`.
- `src/app/index.tsx` dynamically imports `src/session/deviceLogout.ts`, `src/session/removeClinic.ts`, and `clearSession` from `src/security/session/sessionVault.ts`.
- `src/session/removeClinic.ts`, `src/helpers/auth/reconcilePairedClinicBinding.ts`, and `src/helpers/sync/clearApplicationData.ts` dynamically import `src/security/session/sessionVault.ts`.
- Module singletons on this graph: `recyclePromise` and `unlockPromise` in `sessionRefresh.ts`, and the process-local `tail` lock in `sessionLock.ts`, shared by `persistSession`, `sessionVault`, and `deviceLogout`. The Zustand session store in `src/stores/authStore.ts` stays the session state owner (FE-DEC-016).

**Risks:** token storage, tenant binding, singleton identity, and startup order. Moving an alias target without proof is a behavior change.

**Verification:** no move was attempted, so the section 8 suite was not run. This phase does not change code. `eslint-baseline.json` was not rewritten.

**Acceptance:** mapping recorded; token, storage, tenant, and initialization behavior unchanged; unsafe relocations deferred.

**Results (2026-12-17):** Mapping completed. Relocation deferred. The only file edited in this phase is this plan. No runtime source file was moved, renamed, or edited. Nothing was committed, pushed, merged, or deployed. FE-B07 remains Pending and has not started.

## 17. FE-B07 — Selective large-module decomposition

**Status:** Deferred

**Depends on:** FE-B06.

**Default disposition:** defer the candidates below. Recorded Deferred on 2026-12-17. No extraction was performed.

FE-DEC-007 allows extraction only of independently meaningful responsibilities with regression evidence. File length alone is not a reason to split. Search on 2026-12-17 found no colocated test that executes the form hooks or the parser, and no automated test that covers a pure helper extraction with equivalence. Parser algorithms, form state, effects, and database writes were not changed.

Candidates, missing evidence, and disposition:

- `mobile-app/src/helpers/schedule/parseQuickAddAppointment.ts` — parser algorithm. No colocated `*.test.ts` imports `parseQuickAddAppointment` or `createMonthQuickAddAppointment`. `scripts/test-quick-add-parser.ts` still imports the parser, and it is still absent from the `tests` list in `scripts/run-hardening-tests.mts` (ISSUE-037). That script previously failed under `tsx` and was not run or repaired in this phase. It does not establish extraction equivalence. Defer. Parser algorithms were not changed.
- `mobile-app/src/hooks/patients/useAddPatientForm.ts` — form state, effects, and database writes. No file named `useAddPatientForm.test.ts`, and no `*.test.ts` imports `useAddPatientForm`. Nearby `patientSuggestionQuery.test.ts` does not execute this hook. Defer. Form state, effects, and database writes were not changed.
- `mobile-app/src/hooks/schedule/useAddAppointmentForm.ts` — form state, effects, and database writes. No file named `useAddAppointmentForm.test.ts`, and no `*.test.ts` imports `useAddAppointmentForm`. Schedule tests that do exist (`scheduleEvents.test.ts`, `monthViewLayout.test.ts`, timed-event layout tests, `pagerWindow.test.ts`, `scopeDefaultLocation.test.ts`) do not execute this hook. Defer. Form state, effects, and database writes were not changed.
- `mobile-app/src/app/index.tsx` and `mobile-app/src/app/(auth)/qr-scanner.tsx` — lifecycle orchestration already deferred in FE-B05. iOS lifecycle evidence is still unavailable, so these routes were not split. Effects and navigation were not changed.
- `ClinicDatabaseManager.ts`, SQLCipher adapters, and `session/switchClinic.ts` — persistence and session runtime. Existing SQLCipher unit tests (`sqliteHeader`, `sqliteKeyFormat`, `recordIdCache`) do not cover a manager or adapter split, and no test covers extracting `switchClinic`. Do not split. Database writes were not changed.
- Large screens such as `PatientDetailsScreen.tsx`, `SettingsProfileCard.tsx`, sheets, and timed grids already compose nearby modules. No regression evidence for a further extraction. Do not extract. Screen behavior was not changed.

**Risks:** parser, form-write, and database-write behavior changes disguised as file splits; splitting persistence or session runtime.

**Verification:** no extraction was attempted, so the section 8 suite was not run. This phase does not change runtime source. `eslint-baseline.json` was not rewritten. `scripts/test-quick-add-parser.ts` was not modified.

**Acceptance:** no parser, form-state, effect, or database-write behavior change. Eligible extractions completed only with evidence; otherwise deferred. Recorded as Deferred.

**Results (2026-12-17):** Deferred. The only file edited in this phase is this plan. No runtime source file was split, moved, or edited. Parser algorithms, form state, effects, and database writes were not changed. Nothing was committed, pushed, merged, or deployed. FE-B08 remains Pending and has not started.

## 18. FE-B08 — Proven-safe unused-code removal

**Status:** Completed

**Depends on:** FE-B07.

Re-prove lack of use immediately before deletion, including barrels, tests, scripts, config, dynamic `import()`, `require()`, and platform files.

**Remove only after re-proof:**

- `mobile-app/src/components/patients/addPatient/FormFieldSection.tsx`
- `mobile-app/src/components/patients/addPatient/FormSectionErrorTrigger.tsx`
- `mobile-app/src/helpers/api/httpClient.ts`
- `mobile-app/src/hooks/schedule/useSelectedCalendarDay.ts`

**Unused exports that may be removed only if still unreferenced and not required as public barrel surface after review:**

- `DEMO_CUSTOMER_ID` and `PRODUCT_ID` in `mobile-app/src/constants/auth.ts`, plus barrel re-exports
- `PATIENT_FORM_VALIDATION_MESSAGES` in `mobile-app/src/constants/patientForm.ts`, plus barrel re-export

**Keep or defer:**

- `mobile-app/src/components/patients/PatientsListHeader.tsx` and `mobile-app/src/components/payments/PaymentsListHeader.tsx` because feature barrels still export them
- `mobile-app/src/security/clinicSwitch/switchClinic.ts` compatibility alias
- Calendar barrel helpers with no current named importer
- Deprecated aliases still re-exported from public barrels, unless unused-code proof includes those public surfaces
- `reset-project` package script: dangling tooling reference, not unused application code; leave it unless documentation-only handling is enough
- Native module empty `src/index.ts`, `AppTabs.web.tsx`, schema, migrations, and routes

If removal changes lint identities, remap only with correspondence. Do not hide remaining diagnostics.

**Risks:** deleting a dynamic, platform, barrel, or test reference; removing a public compatibility alias; treating a dangling package script as application dead code.

**Verification:** search proof, typecheck, hardening, lint comparison, Android export. Use section 8.

**Acceptance:** only proven-unused code removed; native, route, migration, and public compatibility surfaces preserved.

**Results (2026-12-17):** Completed. Commands ran from `mobile-app`. Expo SDK docs at `https://docs.expo.dev/versions/v57.0.0/` were read before editing. `package.json` has `expo` `~57.0.15` and the lockfile resolves `expo` `57.0.15`. Nothing was upgraded. Nothing was committed, pushed, merged, or deployed. FE-B09 remains Pending and has not started. `implementation-report.md` was not created. `eslint-baseline.json` was not rewritten. `--write` was not used. `ThemedText.tsx` and `ClinicSessionProvider.tsx` were not edited. Prior uncommitted `mobile-app` edits from FE-B01 through FE-B07 were left in place. `sync-service/` was not staged, reverted, or edited. `mobile-app/docs/audit/` was not modified.

Search proof, run immediately before deletion across `src`, `scripts`, `plugins`, tests, barrels, `package.json`, `app.json`, dynamic `import()`, and `require()`:

- `FormFieldSection.tsx` was only a deprecated re-export of `PatientFormDivider as FormDivider` and `PatientFormFieldSection as FormFieldSection`. The symbol `FormFieldSection` occurred only in that file. `addPatient/index.ts` exports `PatientFormFieldSection` from `./PatientFormFieldSection`. Live steps import `PatientFormDivider` from `./PatientFormFieldSection`. The `FormDivider` function in `AddAppointmentDetailsStep.tsx` is local and does not import this file. No script, plugin, test, config, dynamic `import()`, or `require()` referenced the file.
- `FormSectionErrorTrigger.tsx` was only a deprecated re-export of `PatientFormSectionErrorTrigger`. The alias occurred only in that file. `PatientFormSection.tsx` imports `./PatientFormSectionErrorTrigger`. The add-patient barrel does not export the alias.
- `src/helpers/api/httpClient.ts` was only a deprecated re-export of `attachAccessToken`, `retryUnauthorizedRequest`, `toRejectedError`, and `unwrapEnvelope` from `@/helpers/api/httpClientInterceptors`. No import path ended at `helpers/api/httpClient`. `src/api/httpClient.ts` imports `@/helpers/api/httpClientInterceptors` directly, and `src/api/index.ts` re-exports `./httpClient` (the `src/api` module). `httpClientInterceptors.ts` and `src/api/httpClient.ts` were not edited.
- `useSelectedCalendarDay` occurred only in `src/hooks/schedule/useSelectedCalendarDay.ts`. There is no `hooks/schedule` barrel, and no `export *` barrel re-exports it. No dynamic `import()` or `require()` referenced it.
- `DEMO_CUSTOMER_ID` occurred only as the declaration in `src/constants/auth.ts` and the re-export in `src/constants/index.ts`. No named importer and no string `"DEMO_CUSTOMER_ID"`. Both were removed. Neighboring auth path and token-lifetime constants were left unchanged.
- `PRODUCT_ID` occurred only as the declaration in `src/constants/auth.ts` and the re-export in `src/constants/index.ts`. No named importer and no string `"PRODUCT_ID"`. Pairing uses the QR field `productId` in `pairPayload.ts`, `parseValidatedQrPayload.ts`, `types/auth/pairRequest.ts`, and `qr-scanner.tsx`. That field is a GUID from the scanned payload, not this constant. The string `dentrooper360` remains the package name and the `app.json` scheme; those are not imports of `PRODUCT_ID`. The constant and its barrel re-export were removed.
- `PATIENT_FORM_VALIDATION_MESSAGES` occurred only as the declaration in `src/constants/patientForm.ts` and the re-export in `src/constants/index.ts`. No named importer. The constant and its barrel re-export were removed. `PATIENT_FORM_VALIDATION_KEYS` remains and is still imported by `AddPatientEssentialsStep.tsx`. No remaining constant's English message text was edited. The unused messages object was the only place that held `Zip is required`; that wording was not rewritten onto another constant.

Removed:

- `mobile-app/src/components/patients/addPatient/FormFieldSection.tsx`
- `mobile-app/src/components/patients/addPatient/FormSectionErrorTrigger.tsx`
- `mobile-app/src/helpers/api/httpClient.ts`
- `mobile-app/src/hooks/schedule/useSelectedCalendarDay.ts`
- `DEMO_CUSTOMER_ID` and `PRODUCT_ID` from `src/constants/auth.ts` and `src/constants/index.ts`
- `PATIENT_FORM_VALIDATION_MESSAGES` from `src/constants/patientForm.ts` and `src/constants/index.ts`

Kept, with the reason from this pass:

- `PatientsListHeader.tsx` and `PaymentsListHeader.tsx`. `src/components/patients/index.ts` still exports `PatientsListHeader`. `src/components/payments/index.ts` still exports `PaymentsListHeader`.
- `src/security/clinicSwitch/switchClinic.ts`. The plan keeps this compatibility alias. The file is still present. `src/session/switchClinic.ts` was not treated as the same file.
- Calendar barrel helpers. Not listed for removal, and public barrels still export them.
- Deprecated public aliases `AppointmentInlineSelect` (`src/components/schedule/addAppointment/index.ts`) and `WeekPagerHandle` (`src/components/schedule/monthView/index.ts` and `src/types/schedule/index.ts`). The plan says keep them. They still have barrel re-exports.
- `package.json` script `reset-project` (`node ./scripts/reset-project.js`). Left unchanged.
- Native module `src/index.ts`, `AppTabs.web.tsx`, schema, migrations, and routes. Not edited.
- Live neighbors in edited files: other auth constants, `PATIENT_FORM_VALIDATION_KEYS`, `src/helpers/api/httpClientInterceptors.ts`, and `src/api/httpClient.ts`.

`git diff` for the FE-B08 paths is limited to those four deletions and the three constant removals. Other `mobile-app` working-tree edits from earlier phases remain.

The deleted files are absent from `eslint-baseline.json`. The baseline was left unchanged. There is no removed diagnostic identity to remap.

npm printed `Unknown env config "devdir"` on these commands. That warning did not change the exit codes.

| Command | Exit | Outcome |
| --- | --- | --- |
| `npm run typecheck` | 0 | `tsc --noEmit` completed. |
| `npm run test:hardening` | 0 | `hardening: all mobile unit tests passed`. |
| `npm run i18n:check` | 0 | `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | 1 | `eslint: 134 errors, 72 warnings, 6 suppressed`. Added groups, unchanged from the FE-B00 baseline: `src/components/ui/ThemedText.tsx` error `react-hooks/rules-of-hooks` x1, conditional `useNativeColors`; `src/providers/ClinicSessionProvider.tsx` warning `react-hooks/exhaustive-deps` x1, unnecessary `managerVersion`. No removed groups and no count-changed groups. Baseline was not rewritten. |
| `npx expo export --platform android --output-dir artifacts/android-export` | 0 | Android bundle, 3378 modules, same count as FE-B03. The deleted files had no importers, so they were already outside the export graph. The previous export directory was overwritten. This is a JavaScript export, not a native build. Web export was not re-run. |

## 19. FE-B09 — Final verification

**Status:** Completed

**Depends on:** FE-B08.

This is the only phase that creates `mobile-app/docs/maintenance/implementation-report.md`.

**Tasks:**

- Re-run the FE-B00 command set and compare outcomes
- Inspect the full `mobile-app` diff against protected boundaries: routes, params, and scheme; auth, session, and sync; Watermelon schema, migrations, SQLCipher, and storage keys; native permissions, plugins, and identities; dependencies
- Record native evidence actually obtained. Do not claim iOS or full visual compatibility without it
- Write `mobile-app/docs/maintenance/implementation-report.md` covering completed batches, final organization, initial versus final verification, compatibility evidence, deferred findings, blockers, and remaining limitations
- Record newly discovered pre-existing issues in `docs/maintenance/known-issues.md` without fixing them
- Do not retire the cleanup protocol or remove cleanup references from `AGENTS.md`

**Risks:** claiming historical or unrun checks as current; folding deferred extractions into a success report; fixing pre-existing defects in order to make the final comparison green.

**Verification:** section 8, the FE-B00 archive commands, and a full diff inspection against section 6.

**Acceptance:** eligible tasks verified; no new known regressions; deferred work listed; maintainer review artifacts ready.

**Results (2026-12-17):** Completed. Commands ran from `mobile-app`. Expo SDK docs at `https://docs.expo.dev/versions/v57.0.0/` were read before judgment. SDK 57.0.0 targets React Native 0.86, React 19.2.3, and Node.js 22.13.x minimum. Installed `expo` 57.0.15, `react-native` 0.86.2, `expo-router` 57.0.15, and TypeScript 6.0.3 match that line. Local Node `v24.22.1`, npm `11.19.1`. Nothing was upgraded. Nothing was committed, pushed, merged, or deployed. `eslint-baseline.json` was not rewritten. `--write` was not used. `npm audit fix` was not run. The root cleanup protocol in `docs/maintenance/cleanup-plan.md` stays Active. `AGENTS.md` cleanup references were not edited. `docs/maintenance/known-issues.md` was not edited. No new pre-existing defect outside ISSUE-030 through ISSUE-046 was found. Deferred phases stay deferred: FE-B04.2, FE-B05, FE-B06.2, and FE-B07.

Inspection started at HEAD `4a0e7d3a8a49087fafd01791fc3cc04519b993b4` on `refactor/codebase-standrization`. `git diff --name-status -- mobile-app` contains documentation, import-specifier edits, the `ScheduleScreenLayout` rename, and the FE-B08 deletions. `package.json`, `package-lock.json`, `app.json`, `eas.json`, route files, schema, migrations, SQLCipher modules, and storage-key modules are absent from that diff. Source edits are specifier changes, the layout symbol rename and its comment, and removal of four unreferenced re-export files plus `DEMO_CUSTOMER_ID`, `PRODUCT_ID`, and `PATIENT_FORM_VALIDATION_MESSAGES`. No regression from these phases was found, so no source fix was made. `sync-service/` was not staged, reverted, or edited.

`adb` and `emulator` were not on `PATH` in the verification shell (each command exited 1 as unrecognized). The SDK copies were used instead. `%ANDROID_HOME%\platform-tools\adb.exe devices` exited 0 with no device attached. `%ANDROID_HOME%\emulator\emulator.exe -list-avds` listed `Medium_Phone_API_37.0` and exited 0. The emulator was not started. `mobile-app/android` exists. `mobile-app/ios` does not. `xcodebuild` is not available. No Gradle native build and no device visual check were run.

npm printed `Unknown env config "devdir"` on several commands. That warning did not change the exit codes below. The six omitted tests used `npx --yes tsx --tsconfig tsconfig.json <file>` and were not added to `scripts/run-hardening-tests.mts`.

| Command | FE-B00 exit | FE-B09 exit | Outcome |
| --- | --- | --- | --- |
| `npm run typecheck` | 0 | 0 | `tsc --noEmit` completed. |
| `npm run test:hardening` | 0 | 0 | `hardening: all mobile unit tests passed`. Also printed `[ClinicSync] Profile photo backfill stopped ApiError: timeout` before the pass line, as in FE-B00. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/sync/offlineHelpers.test.ts` | 0 | 0 | `networkError: all assertions passed`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/calendar/timedEventLayout/overlap.test.ts` | 0 | 0 | `overlap.test.ts: all tests passed`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/scheduleEvents.test.ts` | 0 | 0 | `scheduleEvents.test.ts: all tests passed`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/calendar/timedEventLayout/layoutTimedDayColumn.test.ts` | 0 | 0 | `layoutTimedDayColumn.test.ts: all tests passed`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/monthViewLayout.test.ts` | 0 | 0 | `monthViewLayout.test.ts: all tests passed`. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/schedule/calendar/timedEventLayout/assignColumns.test.ts` | 0 | 0 | `assignColumns.test.ts: all tests passed`. |
| `npm run i18n:check` | 0 | 0 | `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | 1 | 1 | `eslint: 134 errors, 72 warnings, 6 suppressed`. Added groups are still only `src/components/ui/ThemedText.tsx` error `react-hooks/rules-of-hooks` x1 at `ThemedText.tsx:137:18`, and `src/providers/ClinicSessionProvider.tsx` warning `react-hooks/exhaustive-deps` x1 at `ClinicSessionProvider.tsx:228:5` for unnecessary `managerVersion`. No removed groups and no count-changed groups. Baseline was not rewritten. |
| `npm audit --json` | 1 | 1 | Counts only: 0 info, 0 low, 21 moderate, 15 high, 2 critical, 38 total. `npm audit fix` was not run. |
| `npx expo export --platform android --output-dir artifacts/android-export` | 0 | 0 | JavaScript export, not a native build. Hermes bundle `_expo/static/js/android/entry-b35492b3455df7372c873d1a4f815cd1.hbc` (8.1MB), 3378 modules. FE-B00 was 3381 modules and 8.1MB. The three-module drop is the FE-B03 import-graph change. |
| `npx expo export --platform ios --output-dir artifacts/ios-export` | 0 | 0 | JavaScript export on this Windows host, not a native iOS build. Hermes bundle `_expo/static/js/ios/entry-83c4712377dfb48e13dba93708ff439d.hbc` (7.9MB), 3290 modules. FE-B00 was 3293 modules and 7.9MB. The same three-module drop. |
| `npx expo export --platform web` | 1 | not re-run | FE-B00 failed because `react-native-pager-view` imports native-only `codegenNativeCommands`. This work did not change pager usage. `MonthPager.tsx` and `MonthWeekPager.tsx` still import `PagerView` from `react-native-pager-view`. ISSUE-038 stays deferred. |

The report is `mobile-app/docs/maintenance/implementation-report.md`. Full compatibility is not claimed. Native Android and iOS compile, device visual checks, clinical tab visual comparison, and auth-route extraction were not done.

## 20. What later phases must update

Update this file when a phase starts, completes, defers, or blocks. Set the progress-table status and the phase status field to the same value. Record the commands actually run, their outcomes, pre-existing failures, and any deferral reason.

Do not create `mobile-app/docs/maintenance/implementation-report.md` until FE-B09. Maintainer acceptance of the FE-DEC-003 changeset is already recorded: the CI commit was made and the maintainer ordered the remaining phases. Do not commit or push unless a maintainer explicitly authorizes that action for the phase being executed.
