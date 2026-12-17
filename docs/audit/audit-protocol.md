# Audit Protocol

Status: Adopted (AUD-DEC-007). Further phases are suspended after A02 (AUD-DEC-011). Do not resume A03 or any later phase without explicit maintainer authorization. This protocol applies only if that audit resumes. It does not authorize implementation.

## Authorization
AUD-DEC-001–006 in the decision register define the approved scope. Existing choices may be challenged without restriction on recommendation scope. No implementation begins without explicit maintainer authorization identifying recommendation IDs, scope and permitted effects. Approval of discovery, assessment, recommendation, or a plan alone is not permission to implement. Do not infer permission from general requests to improve code. Existing standardization authorizations remain separate.

## Permitted audit activity
Read source, tests, configuration, documentation, history and CI evidence; research official version-specific documentation, standards and credible alternatives; produce inventories, diagrams, assessments and proposed plans. Write only explicitly authorized audit deliverables. Read-only inspection is preferred; safe local verification requires an authorized scope and isolated environment. Experiments, prototypes and dependency installation require separate approval. No source edits, fixes, migrations, dependency changes, CI changes, commits, pushes, deployments or production access under audit authorization alone.

## Concurrent work
Pin commit SHA and record date, branch and scope. Never reset, stash, overwrite or switch a shared working tree to obtain a baseline. Use committed snapshots or isolated read-only copies. Do not modify active agents' instructions or trackers. Record unstable modules and reconcile changed paths, dependencies and conclusions against accepted baselines. Root governance changes must be coordinated by maintainer. Keep audit deliverables separate from implementation diffs.

## Decision lifecycle
Proposed → under review → accepted/rejected/deferred → separately authorized for implementation → implemented → independently verified. Accepted recommendations are not implementation authorizations. Record approver, date, exact scope, conditions and evidence. Changes to approved scope require renewed approval. Stop on conflicts, uncertain equivalence, missing requirements or unexpected effects; report and seek direction for affected work.

## Safety
Protect patient/clinic/financial data, credentials and tenant boundaries. Use synthetic data; redact evidence. Never run destructive SQL tests, installer/service registration, database resets, remote CI dispatch or production operations without explicit authorization and verified isolation. Escalate urgent security findings promptly; record defects in existing known-issues register only when authorized, otherwise propose linked entries. Do not fix them during assessment.

## Completion report
List snapshot, files reviewed, coverage denominators, findings, alternatives, evidence, limitations, unresolved requirements, changed audit documents and recommended next phase. Distinguish executed checks from reported results. No claim of implementation or verification without evidence.
