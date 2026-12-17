# AGENTS.md — Dentrooper 360

## Scope and authority

These instructions apply throughout this monorepository:
- `backend-api/`: .NET backend API, application, domain, contracts, infrastructure and sync engine.
- `sync-service/`: .NET synchronization service and its management, worker and installation components.
- `mobile-app/`: React Native / Expo mobile application.

Read [Engineering Principles](docs/engineering/principles.md) before working. Read applicable project-level and nested instructions and relevant engineering/architecture documentation before editing. Project-specific instructions refine repository-wide rules; they must not silently weaken them. If instructions, documentation, implementation or requested scope conflict materially, report the conflict and seek maintainer direction before the affected change. Do not assume another agent has read these files.

## Suspended audit

The comprehensive audit stopped after A02. AUD-DEC-011 records that decision. Requirements, findings, recommendations, and evidence under `docs/audit/` remain. Do not resume A03 or any later phase, and do not treat an audit recommendation as implementation work, unless the maintainer explicitly authorizes that resumption.

## Core database safety

This restriction is permanent. Ordinary task authorization cannot bypass it.

Agents must never execute SQL queries or stored procedures against any Core database. This includes production, development, and demonstration databases. It includes read-only SELECT queries, DML, DDL, stored procedure execution, integration tests that connect to Core, and scripts previously approved by the maintainer.

Agents may prepare SQL scripts for maintainer review and may analyze results the maintainer supplies. Only the maintainer executes those scripts against Core.

Use isolated synthetic fixtures, mocks, or non-Core test databases for separately authorized verification.

## Closure

Structural cleanup is complete and is awaiting maintainer acceptance of the [final closure report](docs/maintenance/final-closure-report.md). Until that acceptance, do not open another cleanup pass and do not treat the [cleanup protocol](docs/maintenance/cleanup-plan.md) as Retired.

## Before making changes

1. Identify the requested outcome, affected project and permitted scope.
2. Inspect repository status, applicable instructions, existing implementations, project configuration, tests and relevant contracts. Preserve existing user changes; do not reset or overwrite unrelated work.
3. Identify established conventions and ownership boundaries. Do not assume documentation reflects current implementation; report discrepancies.
4. Identify likely compatibility risks and relevant verification commands from the repository configuration and CI. Establish a baseline when feasible before structural changes.
5. For substantial or ambiguous changes, provide a scoped plan. Obtain approval for new architectural patterns, breaking contracts, new dependencies, schema changes or work outside the authorized scope. Do not block routine, unambiguous, authorized work with unnecessary questions.

## Implementation rules

- Follow EP-001–EP-010: prefer simple, readable, cohesive implementations and existing approved conventions. Respect project and layer boundaries. Do not introduce speculative abstractions, unnecessary interfaces or unrelated refactoring.
- Follow EP-011–EP-014: respect data ownership, compatibility boundaries, tenant/provider isolation, authorization and transactional/synchronization invariants. Do not expose credentials, patient information or production data. Use synthetic data for tests and examples.
- Follow EP-015–EP-017: preserve predictable failure behavior, diagnostic context and verifiability. Do not swallow exceptions, disable security checks or suppress failures merely to obtain a passing build.
- Follow EP-018–EP-020: keep diffs focused; update affected documentation; justify significant technical decisions with evidence. Do not reformat unrelated files or replace existing patterns solely because another approach is fashionable.
- Do not edit generated artifacts manually unless the project explicitly requires it. Use the established generator when authorized and verify its output.
- Do not alter public contracts, dependencies, build configuration or deployment behavior as a side effect of unrelated work.
- Do not commit, push, merge, deploy, run destructive commands, or access production resources unless explicitly authorized for the task. Do not expose secrets in output or logs.

## Verification and completion

Run relevant repository-approved build, test, lint and type-check commands when available and safe. Compare results with the baseline; inspect the diff for unintended behavior, unrelated changes and contract drift. If checks cannot run, state which checks were not run and why. Never claim a check passed without executing it or obtaining trustworthy evidence.

Report the following at completion:
- Scope and summary of changes, with affected paths.
- Verification performed and actual outcomes (including pre-existing failures and unverified areas).
- Compatibility or behavioral changes, if explicitly authorized; otherwise report any suspected drift.
- Deferred findings, risks, documentation discrepancies and decisions requiring approval.

Record defects that are outside the authorized task in the [Known Issues register](docs/maintenance/known-issues.md). Do not turn those findings into fixes without separate authorization.

## Project-specific guidance

Read the instructions within the affected project before editing. Preserve existing platform/tool-specific guidance, including the mobile application's Expo version-specific documentation requirement. Do not invent technology-specific naming or structure rules before the relevant project standards are approved. Where no standard exists, follow the established local pattern and flag material inconsistencies.
