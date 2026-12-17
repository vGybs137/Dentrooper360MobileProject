# Mobile Frontend Standardization Implementation Plan

## 1. Document status

| Field | Value |
| --- | --- |
| Document | Mobile frontend standardization implementation plan |
| Role | Approved execution plan and living progress tracker |
| Status | Approved for execution |
| Scope | `mobile-app` only |
| Commits | Not authorized. Do not commit, push, merge, or deploy from this plan. |
| Branch at approval | `refactor/codebase-standrization` |
| HEAD at approval | `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc` |
| Working tree at approval | Clean |
| Governing documents | Root `AGENTS.md`, `docs/engineering/principles.md`, `docs/maintenance/cleanup-plan.md`; `mobile-app/AGENTS.md`, `mobile-app/docs/maintenance/cleanup-plan.md`, `mobile-app/docs/maintenance/ci-remediation.md` |
| Source | Approved frontend standardization plan |
| Final report | `mobile-app/docs/maintenance/implementation-report.md`, created only in FE-B09 |
| Historical assessment | Preserved at `mobile-app/docs/maintenance/codebase-assessment.md` (assessed commit `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8`). Not a fresh baseline. |

This file is the progress tracker. Later phases must update the progress table and the status field of the phase they execute. They must record verification results, deferrals, and blockers here. They must not create `implementation-report.md` before FE-B09. This plan-writing phase does not implement CI remediation or any structural batch.

Approved decisions FE-DEC-001 through FE-DEC-019 remain in force. Cleanup stays inside `mobile-app`, except the authorized root known-issues update during CI remediation and any later recording of newly discovered pre-existing defects. No dependency upgrades, bug fixes, CI weakening, native-permission changes, schema or migration changes, storage-key changes, or LICENSE changes.

Allowed status values for later updates: Pending, In progress, Completed, Deferred, Blocked.

## 2. Progress

| ID | Phase | Status | Notes |
| --- | --- | --- | --- |
| write-plan | Write implementation plan | Completed | This file. No application, package, lockfile, CI, or known-issues edits. |
| FE-DEC-003 | CI tooling remediation | Completed | Scripts and engine pins restored in `package.json`. `npm run typecheck` exit 0. `npm run lint:ci` exit 1 (ISSUE-031/033). `npm audit --json` exit 1, 38 advisories (ISSUE-032). Lockfile unchanged. FE-B00 has not started. Maintainer acceptance is still required before FE-B00. |
| FE-B00 | Baseline verification | Pending | Depends on accepted CI remediation. Progress notes in this file only. |
| FE-B01 | Documentation alignment | Pending | Depends on FE-B00. No application or config behavior changes. |
| FE-B02 | Naming, formatting, and import consistency | Pending | Depends on FE-B01. |
| FE-B03 | Barrel cycles and type ownership | Pending | Depends on FE-B02. Subtasks FE-B03.1, FE-B03.2, FE-B03.3. |
| FE-B04 | Shared UI organization | Pending | Depends on FE-B03. Subtasks FE-B04.1, FE-B04.2. Wrapper extraction is conditional. |
| FE-B05 | Auth and startup route extraction | Pending | Depends on FE-B04. Default disposition is deferral on this host. |
| FE-B06 | Security and session ownership | Pending | Depends on FE-B05. Mapping is required. Relocation defaults to deferral. |
| FE-B07 | Selective large-module decomposition | Pending | Depends on FE-B06. Default disposition is deferral. |
| FE-B08 | Proven-safe unused-code removal | Pending | Depends on FE-B07. Re-prove lack of use immediately before deletion. |
| FE-B09 | Final verification and report | Pending | Depends on FE-B08. Only phase that creates `implementation-report.md`. |

## 3. Current state

Recorded at plan approval. Re-verify in FE-DEC-003 and again in FE-B00. Do not treat this snapshot or the historical assessment as a live baseline.

- Branch `refactor/codebase-standrization`, HEAD `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc`, working tree clean.
- Installed stack matches Expo SDK 57 docs: `expo` 57.0.15, `react-native` 0.86.2, `expo-router` 57.0.15, TypeScript 6.0.3. Local Node `v24.22.1`, npm `11.19.1`. `mobile-app/.nvmrc` is `24.22.1`. Node.js 24.22.1 bundles npm `11.19.1`.
- `mobile-app/package.json` lacks `engines`, `typecheck`, and `lint:ci`. `CLAUDE.md` is already absent. This implementation plan did not exist at approval and is the tracker created by write-plan.
- Android SDK is present. AVD `Medium_Phone_API_37.0` exists. No device was attached at planning time. Local `mobile-app/android/` exists. No local `mobile-app/ios/` directory. iOS native and runtime verification is unavailable on this Windows host.
- Historical assessment results are not a fresh baseline. Re-run verification after CI remediation.

## 4. Execution order and the CI acceptance gate

Execute in this order:

1. write-plan (this document). Completed.
2. FE-DEC-003 CI tooling remediation, as its own changeset.
3. Maintainer acceptance of that isolated changeset.
4. FE-B00, then FE-B01, FE-B02, FE-B03, FE-B04, FE-B05, FE-B06, FE-B07, FE-B08, FE-B09.
5. `mobile-app/docs/maintenance/implementation-report.md` is written inside FE-B09 only.

CI remediation is a separate changeset. Structural batches FE-B00 onward must not start until that changeset is recorded and the maintainer has accepted it. Later subagents execute those phases. This file only tracks them until a later phase updates the row it owns.

Pause only for CI remediation acceptance, material conflicts, or unresolved regressions. When a later high-risk task is deferred, continue independent authorized work. Stop the affected change and escalate when behavioral or visual equivalence cannot be established (CL-012).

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

**Acceptance:** scripts and engines restored; no app, dependency, or CI-requirement change; isolated diff ready for maintainer review. Stop and wait for maintainer acceptance before FE-B00. This tracker does not authorize the commit. A maintainer must explicitly authorize any commit of that isolated diff.

**Results (2026-12-17):** Completed. Structural cleanup FE-B00 has not started and remains Pending.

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

**Status:** Pending

**Depends on:** accepted CI remediation.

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

## 11. FE-B01 — Documentation alignment

**Status:** Pending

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

## 12. FE-B02 — Naming, formatting, and import consistency

**Status:** Pending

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

## 13. FE-B03 — Barrel cycles and type ownership

**Status:** Pending

**Depends on:** FE-B02.

Break into independently verifiable subtasks. Verify each subtask before starting the next.

### FE-B03.1 UI barrel cycle

**Status:** Pending

- Change `mobile-app/src/components/ui/InlineSelect.tsx` from `@/components/ui` to direct sibling imports of `Button`, `ColorSwatch`, `ThemedIcon`, `ThemedText`, and `DropdownOption`
- Keep `mobile-app/src/components/ui/index.ts` public exports unchanged

### FE-B03.2 Schedule cache type ownership

**Status:** Pending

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

**Status:** Pending

- Break the add-appointment / add-patient cycle with direct module imports:
  - `mobile-app/src/components/schedule/addAppointment/AddAppointmentPatientStep.tsx`: `PatientCard` from `@/components/patients/PatientCard`
  - `mobile-app/src/components/patients/addPatient/AddPatientAppointmentStep.tsx`: `AddAppointmentDetailsStep` from `@/components/schedule/addAppointment/AddAppointmentDetailsStep`
- Keep feature barrel public exports
- This changes module evaluation order. Verify TypeScript, Android export, and sheet composition. If initialization equivalence cannot be established, revert this subtask and defer it

**Leave unchanged:** auth, session, API, and database runtime cycles; Watermelon relation type cycles; public feature-to-`@/components/ui` imports.

**Risks:** initialization-order changes in FE-B03.3; broken schedule cache types if the owner module is bypassed with a new types module; public export drift.

**Verification:** typecheck, schedule tests including `mobile-app/src/helpers/schedule/scheduleEvents.test.ts`, hardening, lint comparison, Android export. Use section 8.

**Acceptance:** structural cycles removed or explicitly deferred; public exports, platform resolution, and initialization behavior preserved.

## 14. FE-B04 — Shared UI organization

**Status:** Pending

**Depends on:** FE-B03.

### FE-B04.1 Inventory and low-risk naming

**Status:** Pending

- Confirm shared primitives remain in `components/ui`, lists in `components/list`, search in `components/search`
- Do not relocate `EventRail`, `SearchToggle`, `KpiCard`, or auth chrome solely by visual similarity
- Rename the layout wrapper symbol in `mobile-app/src/components/schedule/ScheduleScreen.tsx` to `ScheduleScreenLayout`
- Update the only importer `mobile-app/src/components/schedule/ScheduleCalendarViews.tsx`
- Update the comment in `mobile-app/src/helpers/schedule/monthViewLayout.ts`
- Do not rename the schedule route path or the route default export in `mobile-app/src/app/(tabs)/schedule/index.tsx`
- Remap lint identities only if this rename changes diagnostic identity, with one-to-one correspondence

### FE-B04.2 Clinical tab wrapper

**Status:** Pending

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

## 15. FE-B05 — Auth and startup route extraction

**Status:** Pending

**Depends on:** FE-B04.

**Default disposition:** defer extraction. Status stays Pending until the executing phase records Deferred or, if isolated evidence later exists, Completed.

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

## 16. FE-B06 — Security and session ownership alignment

**Status:** Pending

**Depends on:** FE-B05.

Architecture FE-DEC-015 requires a file-level mapping before any move, and forbids redesign of auth cycles, token handling, storage formats, tenant binding, and startup order.

### FE-B06.1 Mapping

**Status:** Pending

Required even if moves are deferred. Record current owner, approved owner, live importers, and relocation class in this section when the batch runs. Planning inventory:

- Device identity lives in `mobile-app/src/helpers/auth/deviceId.ts`; `mobile-app/src/security/pairing/pairingVault.ts` re-exports it; live callers import the helper
- Refresh and restore live in `mobile-app/src/helpers/auth/sessionRefresh.ts`; `mobile-app/src/security/session/tokenRecycle.ts` re-exports it; live callers import the helper
- Clinic switch and removal already live in `session/`; `mobile-app/src/security/clinicSwitch/switchClinic.ts` is an unused alias
- Vault, gates, biometrics, and SecureStore helpers already live under `security/`
- `@/security` is a compatibility barrel; current runtime imports of pairing, vault, recycle, and switch do not go through it except biometrics from `mobile-app/src/app/index.tsx`, `useLoginForm.ts`, and `SettingsSecuritySection.tsx`
- Protected keys include `device_id`, `auth.refreshToken.v1`, `auth.refreshToken.clinic.v1.{customerId}`, `auth.store`, `auth.logoutPending.v1`, `clinic.sqliteKey.v1`

### FE-B06.2 Relocation

**Status:** Pending

**Default disposition:** keep implementations in place.

- Do not move `deviceId`, `sessionRefresh`, `persistSession`, auth HTTP orchestration, vault modules, or session orchestrators unless import order, singleton identity, storage keys, and runtime behavior can be proven equivalent
- Do not convert dynamic `import()` cycle breakers to static imports
- Do not remove public aliases or `@/security` re-exports
- Do not migrate SecureStore usage (FE-DEC-012)
- Default disposition: keep implementations in place, preserve aliases, and treat documentation alignment from FE-B01 plus the mapping as the safe ownership work
- Any later mechanical alias cleanup requires compatibility proof and is otherwise deferred

**Risks:** token storage, tenant binding, singleton identity, and startup order. Moving an alias target without proof is a behavior change.

**Verification if any move is attempted:** hardening auth, session, and vault tests, typecheck, lint comparison, Android export, and auth runtime checks. Without that evidence, do not move files.

**Acceptance:** mapping recorded; token, storage, tenant, and initialization behavior unchanged; unsafe relocations deferred.

## 17. FE-B07 — Selective large-module decomposition

**Status:** Pending

**Depends on:** FE-B06.

**Default disposition:** defer the candidates below. Status stays Pending until the executing phase records Deferred, or Completed for an extraction that has regression evidence.

FE-DEC-007 allows extraction only of independently meaningful responsibilities with regression evidence. File length alone is not a reason to split.

Candidates and default disposition:

- `mobile-app/src/helpers/schedule/parseQuickAddAppointment.ts` — parser algorithm; manual script currently fails under `tsx` (ISSUE-037). Defer split
- `mobile-app/src/hooks/patients/useAddPatientForm.ts` — form state and writes, no dedicated tests. Defer
- `mobile-app/src/hooks/schedule/useAddAppointmentForm.ts` — form state and writes, no dedicated tests. Defer
- `mobile-app/src/app/index.tsx` and `mobile-app/src/app/(auth)/qr-scanner.tsx` — lifecycle orchestration; covered by the FE-B05 deferral
- `ClinicDatabaseManager.ts`, SQLCipher adapters, and `switchClinic.ts` — persistence and session runtime. Do not split
- Large screens such as `PatientDetailsScreen.tsx`, `SettingsProfileCard.tsx`, sheets, and timed grids already compose nearby modules. Do not extract further without evidence

**Risks:** parser, form-write, and database-write behavior changes disguised as file splits; splitting persistence or session runtime.

**Verification:** section 8 for any extraction that is actually attempted. No evidence means defer, not split.

**Acceptance:** no parser, form-state, effect, or database-write behavior change. Eligible extractions completed only with evidence; otherwise deferred.

## 18. FE-B08 — Proven-safe unused-code removal

**Status:** Pending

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

## 19. FE-B09 — Final verification

**Status:** Pending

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

## 20. What later phases must update

Update this file when a phase starts, completes, defers, or blocks. Set the progress-table status and the phase status field to the same value. Record the commands actually run, their outcomes, pre-existing failures, and any deferral reason.

Do not create `mobile-app/docs/maintenance/implementation-report.md` until FE-B09. Do not start FE-B00 until the FE-DEC-003 changeset is recorded and the maintainer has accepted it. Do not commit or push unless a maintainer explicitly authorizes that action for the phase being executed.
