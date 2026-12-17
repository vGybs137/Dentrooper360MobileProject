# Assessment Standards

## Evidence
Every material finding cites repository path, symbol, line range where practical, and commit SHA; link relevant tests, documentation or history. External claims cite authoritative source URL, version and access date. Distinguish observed, reported, inferred and unknown. Do not invent historical rationale. Verify documentation against implementation; record conflicts. Use sanitized excerpts only.

## Inventory and coverage
Enumerate tracked files at pinned SHA; include handwritten source, tests, scripts, SQL, configuration, build/CI and installation code. Classify generated/vendor/binary/assets/migrations and protected artifacts with reason and review depth. Protected does not mean invisible: assess their architectural role and risks without editing. Every eligible file receives substantive individual review, not merely a filename or automated metric. Review relevant configuration and tests as first-class engineering artifacts. Track additions, removals and moves on rebaseline; invalidate affected reviews and cross-file conclusions. No sampling substituted for exhaustive coverage.

Source-file-register.csv header:
```csv
file_id,project,path,baseline_sha,blob_sha,category,eligibility,exclusion_reason,responsibilities,dependencies,findings,recommendation_ids,disposition,review_status,evidence,reviewer,review_date
```
Disposition: retain/simplify/decompose/consolidate/rename/remove/protected/defer. Multiple recommendations may link to one file. Review status: pending/in_review/reviewed/recheck_required/blocked. Reviewed requires actual inspection, evidence and rationale, including retain. Record excluded artifacts separately in same register. Coverage = reviewed eligible files / all eligible files at reconciled baseline; report numerator, denominator, exclusions, blocked and recheck counts. Unknown denominator means unknown coverage, not zero or 100%.

## File-level review checklist
Assess responsibility/cohesion, naming (folder/file/type/member), control flow, method complexity, duplication, abstraction necessity, dependency direction, error handling, state/side effects, security, testability and consistency. Examine callers and runtime discovery before recommending removal or extraction. Propose concrete target ownership and simpler alternatives, not arbitrary splits. Identify exact behavior invariants, edge cases and verification needs.

## Feature-level review
Inventory features from routes, APIs, jobs, UI, installer and operational workflows; distinguish implemented, partial and planned. Trace entry point to persistence and cross-project interactions, including data ownership, authorization, failure/retry, concurrency, offline and recovery. Compare current approach with viable alternatives. Record requirements, evidence, decision IDs and end-to-end tests. Cross-project features have one canonical assessment with linked project contributions.

## Architecture, dependency and standards review
Inventory explicit and implicit decisions at ecosystem/project/module/feature levels. Review every significant pattern and boundary, including reasons for retention. Inventory direct runtime/dev/build dependencies and resolved transitive graph; assess all direct production dependencies and material transitive risks, lifecycle, licensing, compatibility, security, overlap and replacement cost. Review every applicable root/project standard and enforcement mechanism; propose changes separately. Do not mistake popularity for fit.

## Quality and verification
Record baseline build/test/lint/audit results, command, environment, failures/skips and safety limitations when available. Do not run unsafe tests. Recommend characterization tests for poorly covered behavior, but do not add them without approval. Distinguish static evidence from executed verification. Independent reviewer checks coverage, traceability, alternatives, cross-project consistency and unresolved risks. A successful build alone does not prove equivalence.
