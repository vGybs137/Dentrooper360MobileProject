# Evaluation Framework

Status: Adopted audit methodology (AUD-DEC-007). Further audit phases are suspended (AUD-DEC-011). EP-001–EP-020 remain the engineering principles. Use this framework only if the maintainer resumes the audit.

## Requirements first
Record requirement ID, statement, source, owner, status (confirmed/inferred/unknown), category (mandatory constraint/preference/current decision), acceptance measure and affected workflows. Do not infer requirements from implementation alone. Ask maintainer about missing material constraints: scale, offline duration, sync latency, availability, hosting/runtime, Core integration, privacy obligations, deployment, support capacity and budget. Do not invent numerical targets or regulatory applicability.

## Decision analysis
For each significant choice, describe actual implementation, requirement links, original rationale (documented or unknown; inferred rationale labeled separately), benefits, drawbacks, failure modes and evidence. Compare retain-current, simplest viable alternative and other credible options; explain why alternatives are excluded. Include migration effort, compatibility, operational cost, reversibility, team skills and long-term maintenance. Evaluate both target suitability and whether migration is worthwhile now. Recommend retain, standardize, simplify, decompose, consolidate, refactor, redesign, replace, remediate or defer.

## Hard gates
Security/privacy, correctness/data integrity, mandatory functional and operational requirements, and approved compatibility constraints cannot be traded away by a score. A proposal requiring changed constraints or breaking contracts is eligible for discussion but marked conditional, with explicit approval and migration requirements. Never recommend weakening security to simplify code.

## Comparative rubric
Use the existing priority order in engineering/principles.md. For each option rate security/privacy, correctness, compatibility, reliability, maintainability, simplicity, performance, extensibility and operational cost as strong/adequate/weak/unknown, with rationale and evidence. Mark hard gates pass/fail/unknown/conditional. Include confidence high/medium/low and uncertainty. No aggregate score by default; numerical weights require maintainer approval and sensitivity analysis. Do not manufacture precision from unsupported estimates.

## Simplicity test
For each abstraction ask what real requirement it serves, what would happen if removed, and whether a direct implementation or composition is clearer. Evaluate indirection, state duplication, coupling, cognitive load, lifecycle, testability and failure semantics. Do not impose arbitrary file lengths, interface counts or layer counts. Prefer cohesive responsibilities over fragmentation. Similar code is not necessarily duplicated business knowledge. Preserve intentional platform and domain distinctions.

## Recommendation record
ID, scope, current approach, requirements, original rationale, evidence, alternatives and comparison, recommendation, benefits/trade-offs, risk, effort range and confidence, dependencies, migration/rollback, behavior/contract impact, verification plan, status and approval. Separate behavior-preserving refactors from redesigns, dependency changes and defect remediation. Use explicit unknowns where evidence is unavailable.
