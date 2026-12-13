# Mobile CI Tooling Remediation (FE-DEC-003)

Status: Authorized separate prerequisite to structural cleanup. Scope: restore existing intended verification commands, not application behavior or dependency upgrades. Review and commit separately before FE-B00.

## Evidence

Assessment ISSUE-030: .github/workflows/mobile-app.yml expects package.json engines.node, engines.npm, typecheck and lint:ci, which were absent at assessed commit. Workflow reads engine values before npm ci --engine-strict. Historical local environment Node 24.22.1 / npm 11.19.1; .nvmrc reported 24.22.1. Verify current manifest, workflow, .nvmrc, CI Node distribution's npm version and lockfile before editing; historical values are not automatic pins.

## Authorized actions

1. Inspect current state and confirm expected exact Node/npm pins. Restore engines only when verified compatible with existing workflow and environment; do not change .nvmrc or install new tooling merely to force a match. Escalate pin conflicts.
2. Restore typecheck as existing tsc --noEmit invocation, and lint:ci as existing node scripts/check-lint-baseline.mjs invocation, after checking the script's expected arguments and output. Preserve other scripts. Prefer manifest-only changes. If lockfile metadata must be synchronized, verify no resolved version, integrity or dependency graph changes. Any broader workflow/tooling change requires separate approval.
3. Validate script invocation, engine checks and CI-equivalent safe verification. Use existing locked dependencies; do not run npm audit fix or introduce packages. Record actual diagnostics, warnings and audit failure. Do not suppress rules, refresh lint baseline to hide existing mismatches or fix ThemedText/other application defects.
4. Update ISSUE-030 classification/status with actual evidence, preserving history and concurrent entries. Report remaining failures, especially ISSUE-031/033 and audit. A runnable pipeline is not necessarily passing; report accurately.

No source changes, remote workflow dispatch, publishing, EAS jobs, production access, commits or pushes without explicit authorization. Maintainer reviews the isolated diff before cleanup begins. Suggested commit: fix(mobile-ci): restore verification scripts and engine pins.
