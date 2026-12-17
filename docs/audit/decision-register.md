# Audit Decision Register

## Approved scope
Maintainer explicitly confirmed that fundamental architecture and technology replacements, rewrites, migrations and breaking changes may be recommended, but no implementation starts without approval (conversation, 2026-12-17). The broader review objectives were requested in the preceding discussion.

| ID | Decision | Status |
|---|---|---|
| AUD-DEC-001 | Reconsider existing architectural decisions | Approved audit scope |
| AUD-DEC-002 | Challenge technologies and dependencies | Approved audit scope |
| AUD-DEC-003 | Reevaluate standards and patterns | Approved audit scope |
| AUD-DEC-004 | Recommend fundamental replacements, rewrites, migrations and breaking changes | Approved audit scope |
| AUD-DEC-005 | Assess every eligible source file and implemented feature | Requested audit scope |
| AUD-DEC-006 | No new implementation without explicit maintainer approval | Approved authorization boundary |
| AUD-DEC-007 | Adopt the A00 audit governance package | Accepted by the maintainer, 2026-12-17, as recorded in the A02 task. Protocol file headers were left as Proposed. The disposition lives here. |
| AUD-DEC-008 | Accept the A01 discovery | Accepted, 2026-12-17, with follow-ups: reconcile R01–R03, keep open questions, review protected SQL in a later phase, and revalidate concurrent standardization. A01 did not review source files. |
| AUD-DEC-009 | Accept R01–R15 as confirmed product requirements | Accepted by the maintainer in the completed interview, 2026-12-17. Undecided items stay open. This is not an implementation authorization. REQ-042 is not yet in the agent instructions. |
| AUD-DEC-010 | Provisional acceptance of A02 | The maintainer provisionally accepted `68744ca37f1e3bac847ba84758dd8faec91fdaf5` on 2026-12-17, subject to the section 20 reconciliation. Standardization commits are evidence and are not formal acceptance of the cleaned ecosystem. |
| AUD-DEC-011 | Suspend the comprehensive audit after A02 | Decided by the maintainer, 2026-12-17. Priority becomes: complete standardization and targeted codebase simplification, then resume feature development. A03–A13 are suspended, not completed and not rejected. Requirements, findings, recommendations, and evidence remain. This row does not authorize implementation or feature work. Resuming the audit needs a later decision. |
| AUD-DEC-012 | Accept standardization closure | Accepted by the maintainer, 2026-12-17. `docs/maintenance/final-closure-report.md` and the standardized, simplified trees of `backend-api`, `sync-service`, and `mobile-app` are accepted, including the documented verification limitations and deferred issues. The root cleanup protocol is Retired. This row does not resume A03–A13, does not authorize remediation, and does not withdraw AUD-DEC-011. |

These entries authorize evaluation only, except AUD-DEC-012, which accepts the completed standardization closure. Existing cleanup decisions remain the record of how that work was bounded. This package is not itself an implementation authorization. AUD-DEC-007 and AUD-DEC-008 do not authorize implementation. AUD-DEC-011 stops further audit phases. It does not withdraw the earlier records. REQ-042, which AUD-DEC-009 recorded as not yet present in the agent instructions, is recorded in root `AGENTS.md` and `sync-service/AGENTS.md`.

## Recommendation register

Assessed in A02 on 2026-12-17. Full analysis is in [system-assessment.md](system-assessment.md). None of these rows is an implementation authorization. Disposition here means the assessor's recommendation, not the maintainer's decision. Maintainer disposition stays empty. A09, which would have recorded those dispositions, is suspended under AUD-DEC-011.

| ID | Scope | Recommendation | Evidence / assessment link | Disposition | Implementation authorization |
| --- | --- | --- | --- | --- | --- |
| REC-AUD-0001 | Ecosystem topology | Retain the mobile app, cloud API, sync agent, and cloud replica. | system-assessment.md §3 | Recommended retain. Confidence high. | None |
| REC-AUD-0002 | Data ownership | Treat Core as the clinical system of record. Core wins conflicts (REQ-043). | system-assessment.md §4 and §17 | Recommended standardize. Refined by REC-AUD-0014. | None |
| REC-AUD-0003 | Mobile writes | Limit device and API mutations to appointments and patients. | system-assessment.md §6. REQ-031 | Recommended redesign. Confidence medium. | None |
| REC-AUD-0004 | Clinical delete | Enforce non-destructive, conditional delete on the server. | system-assessment.md §7. REQ-032, REQ-033 | Recommended remediate. Predicate blocked. | None |
| REC-AUD-0005 | Pairing | Core decides device pairing authorization. A Core-generated QR is the pairing input. Do not remove CRM until its responsibility is known. | system-assessment.md §20.2. REQ-029, REQ-059 | Active. Recommended standardize. Confidence high on the split, low on CRM's job. REC-AUD-0015 is the same item. | None |
| REC-AUD-0006 | Cloud tenant secret | Keep the host API-key fallback until the maintainer decides REQ-Q-006. The committed resolver and Tenant-Registry.md now agree that the fallback exists. | system-assessment.md §20.1. Revalidated at e93c9e6. | Recommended only if the maintainer rejects the fallback. | None |
| REC-AUD-0007 | Tenant context | Pass an explicit tenant context for work that outlives the run. | system-assessment.md §9 and §20.1. Engine rename landed. Ambient context unchanged. | Recommended redesign after cleanup. Standardization is not formally accepted. | None |
| REC-AUD-0008 | Core integration | Keep the SQL package until Core has a supported API. Review every script in A06. | system-assessment.md §11 | Recommended retain. | None |
| REC-AUD-0009 | Wire contracts | Keep the API contract as the compatibility source. No shared assembly during cleanup. | system-assessment.md §10 | Recommended standardize after cleanup. | None |
| REC-AUD-0010 | First-sync receipt | Earlier advice was to defer a durable store. | system-assessment.md §5 and §17 | History. Replay safety is unverified. REC-AUD-0013 does not mandate a table. | None |
| REC-AUD-0011 | Future product | Defer general notifications, reminders, and dashboards. Do not defer Core-rejection feedback. | system-assessment.md §13 and §20.3. REQ-034, REQ-044 | Recommended defer for REQ-034 only. Rejection feedback is REC-AUD-0014. | None |
| REC-AUD-0012 | Excluded product | Do not add extension points for documents, charting, prescriptions, or messaging. | system-assessment.md §13. REQ-035 | Recommended retain the exclusion. | None |
| REC-AUD-0013 | Sync checkpoints | Resume from the last safely committed checkpoint and retry until success or definitive rejection. The requirement does not name the storage medium. | system-assessment.md §17 and §20.5. REQ-049 | Recommended. Confidence medium. Replay safety unknown. | None |
| REC-AUD-0014 | Core rejection | Revert a rejected mobile edit, notify the user, and define dependent edits. Do not treat a timeout as a rejection. | system-assessment.md §17. REQ-043, REQ-044 | Recommended remediate. Dependent set blocked. | None |
| REC-AUD-0015 | Pairing | Earlier text said to stop using CRM. | system-assessment.md §20.2 | Consolidated into REC-AUD-0005. Inactive. Identifier kept. | None |
| REC-AUD-0016 | Permissions | Enforce Core provider permissions. Keep modification and sync metadata. | system-assessment.md §17. REQ-060, REQ-064 | Recommended remediate. Confidence high. | None |
| REC-AUD-0017 | Recovery | Keep one server. Challenge rehearsal-only-on-failure against the one-hour RTO. Do not change that choice without the maintainer. | system-assessment.md §17. REQ-070, REQ-075 | Recommended challenge. The rehearsal rule stands. | None |
| REC-AUD-0018 | Operations signals | Add health, lag, and last-success signals before a paid monitoring product. | system-assessment.md §17. REQ-075, REQ-076 | Recommended remediate. Confidence medium. | None |
| REC-AUD-0019 | Photo bytes | Compare SQL Server, a server filesystem, and external object storage. Do not select one yet. | system-assessment.md §20.4. REQ-070, REQ-071 | Deferred selection. Confidence low. | None |
| REC-AUD-0020 | Reconnect | Check session and minimum version before sync. Keep the pending queue. | system-assessment.md §17. REQ-067, REQ-073 | Recommended remediate. Confidence medium. | None |
| REC-AUD-0021 | Device integrity and capture | Block rooted and jailbroken devices. Limit capture blocking to sensitive screens once they are listed. | system-assessment.md §17. REQ-065, REQ-066 | Recommended remediate. | None |

Use further IDs from REC-AUD-0022 if the audit resumes. A09 is suspended, so do not add maintainer dispositions under that phase while AUD-DEC-011 stands. A rejected or deferred recommendation is not an implementation task. Preserve history.

## Discovered decisions (A01)

Inventoried 2026-12-17 against baseline `1c77f210efce67a46ec084567cdc450c8c580f3a`. These rows are not audit recommendations and are not implementation authorizations. Rationale is quoted from a document or marked unknown. Inferred rationale is not used.

Project cleanup decisions keep their existing IDs. Statements are the decision-table text. Sources:

- Backend: `backend-api/docs/maintenance/cleanup-plan.md` (2026-12-13), also `backend-api/docs/engineering/architecture.md`.
- Sync service: `sync-service/docs/maintenance/cleanup-plan.md`, also `sync-service/docs/engineering/architecture.md`.
- Mobile: `mobile-app/docs/maintenance/cleanup-plan.md`, also `mobile-app/docs/engineering/architecture.md`.

| ID | Decision | Disposition in source | Original rationale beyond the decision text |
| --- | --- | --- | --- |
| DEC-001 | Retain thin Domain and Infrastructure persistence models. | Approved direction | Unknown before 2026-12-13. |
| DEC-002 | Centralize public transport contracts during cleanup after dependency checks. Defer blocked groups. | Conditional | Unknown before that decision. |
| DEC-003 | Target dependency inversion for API photo repositories. Defer the change and the audit-wiring review. | Deferred | Unknown. |
| DEC-004 | Consolidate Application auth under Security, preserving behavior. | Approved cleanup | Unknown before that decision. |
| DEC-005 | Remove unused code only when removal is proven safe. | Conditional | Cleanup safety rule. |
| DEC-006 | Keep Core push assembly scanning. Keep other registrations explicit. | Approved | Unknown before that decision. |
| DEC-007 | Seal safe implementations. Do not seal public contracts. | Conditional | Unknown. |
| DEC-008 | Defer controller helper consolidation. | Deferred | Unknown. |
| DEC-009 | Rename redundant first-sync internal types after compatibility checks. | Conditional | Unknown. |
| DEC-010 | Plan NuGet remediation separately. No dependency changes in cleanup. | Separate task | Triggered by a reported advisory, not a product feature. |
| DEC-011 | Reject .NET 10 for the API. Keep `net9.0`. | Rejected migration | Decision text cites the server runtime. Deploy doc names the .NET 9 Hosting Bundle. |
| DEC-012 | Adopt the approved backend coding conventions. | Approved | The conventions file is the standard. Why each rule was chosen: not re-derived here. |
| SS-DEC-001 | Retain Worker concrete engine and Sync coordination. | Retain | Unknown before 2026-12-13. |
| SS-DEC-002 | Retain ambient tenant runtime. Prefer explicit context later. | Defer redesign | Unknown. |
| SS-DEC-003 | Align Worker namespaces. | Conditional on compatibility | Unknown. |
| SS-DEC-004 | Align Wizard folders and namespaces. | Conditional | Unknown. |
| SS-DEC-005 | Defer cross-project SID/ACL consolidation. | Retain copies | Unknown. |
| SS-DEC-006 | Remove only proven-safe unused code. | Conditional | Cleanup safety rule. |
| SS-DEC-007 | Rename engine, first-sync, and photo async symbols. | Conditional | In progress in the dirty tree only. Not baseline. |
| SS-DEC-008 | Seal eligible test classes by default. | Conditional | Unknown. |
| SS-DEC-009 | Remove the nested installer workflow after proof. | Conditional | GitHub does not load nested workflows. |
| SS-DEC-010 | Plan NuGet remediation separately. | No dependency changes | Reported advisory. |
| SS-DEC-011 | Preserve credential fallback until policy is verified. | Defer behavioral change | Conflicts with committed `Tenant-Registry.md`. |
| SS-DEC-012 | Align C# conventions with the backend. | Apply | Unknown beyond consistency with approved standards. |
| SS-DEC-013 | Keep transport contracts inside Worker. No new assembly and no backend reference. | Approved for cleanup | Why the DTOs were duplicated originally: unknown. |
| SS-DEC-014 | Preserve operational contracts. | Mandatory for cleanup | Contract list is in the sync engineering architecture. |
| SS-DEC-015 | Try an MSI/Bundle compile baseline when safe. | Mandatory attempt | Not a product feature. |
| FE-DEC-001 | Retain the technical-layer architecture. | Apply | Unknown before 2026-12-13. |
| FE-DEC-002 | Proven-safe unused-code removal only. | Conditional | Cleanup safety rule. |
| FE-DEC-003 | CI tooling remediation is a separate changeset. | Separate task | ISSUE-030 records a later script restoration. |
| FE-DEC-004 | Lint baseline edits must be reviewed and must not hide violations. | Apply | Unknown beyond that rule. |
| FE-DEC-005 | Auth screen extraction only with lifecycle evidence. | Conditional | Not done. `components/auth` is absent. |
| FE-DEC-006 | Shared clinical tab wrapper only with visual evidence. | Conditional | Not done. |
| FE-DEC-007 | Split large files only by independent responsibility. | Conditional | Unknown. |
| FE-DEC-008 | EditorConfig is guidance. Do not enforce Prettier. | Apply | Unknown. |
| FE-DEC-009 | Android and iOS are production. Keep web code without promising web support. | Apply | Unknown before that decision. |
| FE-DEC-010 | Investigate the microphone permission separately. Leave the declaration. | Preserve | No product requirement found. |
| FE-DEC-011 | npm remediation is a separate plan. | No upgrades | Reported advisories. |
| FE-DEC-012 | Keep SecureStore. Defer splitting storage. | Defer migration | Unknown before that decision. |
| FE-DEC-013 | Do not change the license until it is reviewed. | Preserve | License purpose was not re-derived. |
| FE-DEC-014 | Import rules, and cycle removal only when safe. | Conditional | Unknown. |
| FE-DEC-015 | Align security and `session/` only if runtime behavior stays the same. | Conditional | Unknown. |
| FE-DEC-016 | Keep the current state libraries and their jobs. | Apply | Original selection rationale: unknown. |
| FE-DEC-017 | Keep NativeWind, tokens, and current visuals. | Preserve | Unknown before that decision. |
| FE-DEC-018 | Follow the TypeScript and React naming rules. | Apply | The coding-standards file is the standard. |
| FE-DEC-019 | High-risk UI changes need functional, visual, and native evidence, or they wait. | Mandatory for cleanup | Unknown. |

## Implicit and cross-project decisions

These have no earlier ID. They are labeled from evidence. They are not recommendations.

| ID | What exists | Evidence | Rationale |
| --- | --- | --- | --- |
| ARC-001 | Three applications, no shared project references, duplicated HTTP contracts. | Solution files and csproj references. SS-DEC-013. | Original rationale for the split: unknown. Current cleanup decision forbids a shared contracts assembly. |
| ARC-002 | One SDK pin (`10.0.402`, no roll-forward) builds `net9.0` and `net10.0`. | `global.json`, project TFMs, DEC-011. | API TFM rationale is the server bundle. Why the SDK is 10.0.402 specifically: unknown. |
| ARC-003 | Sync packaging is Windows-only: service, WinForms, WiX 5, Burn, desktop runtime 10.0.9. | Installer and bundle projects. | Product rationale for Windows-only: unknown beyond the current deployment design. Runtime 10.0.9 versus SDK 10.0.402 was not explained. |
| ARC-004 | Cloud clinical store is SQL Server via EF Core. Photos are person row bytes. | `ClinicDbContext`, photo repositories. | Object storage was not found. Why bytes were chosen: unknown. |
| ARC-005 | Core is an external SQL Server reached only through the installer SQL package and SqlClient. | Wizard `sql/`, worker data access. Core source is not in the repo. | Why procedures instead of a Core API: unknown. |
| ARC-006 | Core push covers the `SyncTableNames` set. Cloud-to-Core pull and ack cover persons, patients, and appointments. | API pull map, SQL apply scripts `02`–`04`. | Why the sets differ: unknown. REQ-Q-001, REQ-Q-002. |
| ARC-007 | Mobile offline store is WatermelonDB schema 7 on SQLCipher, with eight tables. | `schema.ts`, FE-DEC-016. | Retention is decided. Original selection: unknown. |
| ARC-008 | CRM is an external HTTP validator, not a table in this repo. | `CrmCustomerValidationClient`. | Unknown beyond the verify flow. |
| ARC-009 | IIS on Windows Server 2022 with co-located SQL is the written API runbook. Public origin `mobile.dentrooper.com`. | `backend-api/deploy/windows-server-2022.md`. | Whether this is the only allowed host: unknown. REQ-Q-003. |
| ARC-010 | On-prem and cloud sync share one scheduler. Cloud tenancy is files under ProgramData. | Committed sync architecture deployment section. `FileTenantRegistry`. | Unknown beyond that design. |
| ARC-011 | First-sync receipts and Manager history are in process memory. Checkpoints for first sync and photos are files. | `FirstSyncBatchReceipts`, `InMemorySyncStatusStore`, file stores. | Unknown. Conflicts with broader recovery language in the committed architecture. |
| ARC-012 | Login requires an authenticated caller. Pair and refresh are anonymous. | `AuthController`. `CUTOVER.md` forbids anonymous mobile sync. | The token kind required at login was not fully traced. REQ-I-007. |
| ARC-013 | Password check accepts desktop and Core hash forms. | `CUTOVER.md`, `ProviderPasswordProtector`. | Documented interchangeability. Older product rationale: unknown. |
| ARC-014 | License material is decrypted with the existing Core cipher rather than a new license service. | `TripleDesCipher`, `SP_GetLicenseData`. | Compatibility with the existing format is the stated reason in ISSUE-022. A maintainer requirement to keep that algorithm forever was not found. |
| ARC-015 | Web code stays, and web is not a production target. | FE-DEC-009. | Unknown before that decision. |

No ARC row selects a replacement. A02 may challenge these rows. It may not treat unknown rationale as a reason to keep or discard a design.
