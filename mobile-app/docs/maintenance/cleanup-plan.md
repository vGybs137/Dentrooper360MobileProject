# Mobile Application Structural Cleanup Plan

Status: Closed (2026-12-17). The maintainer accepted [final closure](../../../docs/maintenance/final-closure-report.md) and Retired the [root cleanup protocol](../../../docs/maintenance/cleanup-plan.md). Approved decisions are preserved. Implementation is recorded in the implementation report and the simplification report. This plan does not authorize a new cleanup pass. Scope: mobile-app under the retired [root cleanup protocol](../../../docs/maintenance/cleanup-plan.md). Baseline: [assessment](codebase-assessment.md), commit c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8. Preserve the historical assessment.

## 1. Approved decisions

| ID | Direction | Disposition |
|---|---|---|
| FE-DEC-001 | Retain technical-layer architecture with explicit ownership | Apply |
| FE-DEC-002 | Proven-safe unused code removal | Conditional |
| FE-DEC-003 | Separate CI tooling remediation before cleanup | Separate task/commit |
| FE-DEC-004 | Reviewed mechanical lint baseline adjustments | No hiding violations |
| FE-DEC-005 | Controlled auth/startup screen extraction | Conditional on lifecycle evidence |
| FE-DEC-006 | Shared clinical tab wrapper | Conditional on visual/lifecycle evidence |
| FE-DEC-007 | Selective behavior-preserving decomposition | Conditional |
| FE-DEC-008 | EditorConfig; defer Prettier enforcement | Apply non-breaking preferences |
| FE-DEC-009 | Android/iOS production only | Retain web code/config |
| FE-DEC-010 | Investigate microphone permission separately | Preserve now |
| FE-DEC-011 | Separate high-priority npm remediation planning | No upgrades |
| FE-DEC-012 | Retain SecureStore; separate storage responsibilities long term | Defer migration |
| FE-DEC-013 | Preserve license pending review | No license changes |
| FE-DEC-014 | Import consistency and safe structural cycle removal | Conditional |
| FE-DEC-015 | Security/session ownership alignment | Conditional on runtime equivalence |
| FE-DEC-016 | Retain state libraries and ownership | Apply |
| FE-DEC-017 | Existing NativeWind and tokens | Preserve visuals |
| FE-DEC-018 | TypeScript/React conventions | Apply |
| FE-DEC-019 | Functional, visual and native verification | Mandatory evidence or defer |

Additional maintainer instruction: consolidate CLAUDE.md and CURSOR.md into CURSOR.md, retaining AGENTS.md as authority and its Expo SDK 57 requirement. Delete CLAUDE.md explicitly during governance integration; archive extraction alone cannot delete it.

## 2. Separate prerequisite: CI tooling remediation

FE-DEC-003 authorizes a separate task before FE-B00, not general CI changes in cleanup. See [ci-remediation.md](ci-remediation.md). Restore missing package scripts and exact engine pins after verifying intended environment. Keep existing lint debt and audit failure visible; no upgrades or app changes. Review/commit independently and record the new baseline. If blocked, report and obtain maintainer direction before cleanup. A working verification pipeline need not be green when existing defects remain.

## 3. Execution batches

| Batch | Work | Gate |
|---|---|---|
| FE-B00 | Current branch/SHA/status, post-remediation baseline | Actual commands, diagnostics, tests, exports, native/runtime availability |
| FE-B01 | README, module docs and agent instruction alignment | Current vs target accurate; no application/config changes |
| FE-B02 | Naming, formatting and imports | Typecheck, diagnostic comparison, tests, export; preserve platform/route identity |
| FE-B03 | Safe UI/feature barrel cycles and type ownership | Initialization/public exports, schedule tests, no auth cycle redesign |
| FE-B04 | Shared UI organization and clinical tab wrapper | Visual and lifecycle comparison; Android/iOS evidence or defer |
| FE-B05 | Auth/startup screen extraction | Navigation, redirect, restore, pairing, startup and lifecycle equivalence |
| FE-B06 | Security/session ownership | File-level mapping; token, storage, clinic isolation, import order and runtime checks |
| FE-B07 | Selective large-module decomposition | Pure extraction only with adequate regression evidence; preserve parser, form and writes |
| FE-B08 | Proven-safe unused code removal | Search dynamic/platform imports, barrels, tests/tooling; preserve native/routes/migrations |
| FE-B09 | Final verification | Compare against B00; disclose unverified checks and blocked work |

Create actionable implementation-plan.md before source changes, with task IDs, actual paths, dependencies, risks, verification and progress. Obtain approval once, then execute independently verifiable batches; escalate only material conflicts or blockers. Continue independent work where safe. Produce implementation-report.md at completion.

## 4. Safety and verification

Historical agent results: TypeScript, hardening, i18n and Android JS export passed. ESLint comparison failed (134 errors, 72 warnings, 6 suppressed; added ThemedText conditional hook and ClinicSessionProvider dependency diagnostic). Web export failed; iOS export and native builds unverified. npm audit reported 37 (2 critical, 15 high, 20 moderate). Re-establish current evidence; do not treat historical results as fresh. Use existing commands and relevant additional colocated tests. Run same test selections/configurations for comparisons. Do not treat Android JS export as a native build.

Inspect exact diagnostics, not just counts. Allow reviewed path/identity remaps after moves only with one-to-one correspondence; keep pre-existing mismatch visible. Never regenerate baseline to conceal added diagnostics, disable rules or alter test expectations. Correct introduced regressions, not pre-existing defects. High-risk auth/session/UI work requires appropriate isolated native/runtime/visual checks, otherwise defer. No production data, secrets, remote EAS jobs, publishing or deployment. Do not change native permissions, schema, migrations, storage keys, dependencies or release settings.

## 5. Deferred work and acceptance

Record issues in root register without overwriting concurrent work. Prioritize separate vulnerability planning, conditional hook remediation and sensitive logging review; no fixes during cleanup. Preserve web fallback, microphone permission, existing license and preferences storage. Keep CI remediation distinct from cleanup and dependency upgrades.

Acceptance: eligible tasks verified, no new known regressions, visual/functional/native contracts preserved, outstanding blockers explicitly listed and maintainer review complete. Do not retire root cleanup protocol or remove temporary AGENTS references until ecosystem-wide approval; then retire plans and remove temporary cleanup references in root and project instructions.
