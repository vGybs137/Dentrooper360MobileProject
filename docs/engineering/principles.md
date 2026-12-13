# Engineering Principles


| Field     | Value                                |
| --------- | ------------------------------------ |
| Version   | 1.0                                  |
| Status    | Approved principles                  |
| Scope     | Entire Dentrooper 360 monorepository |
| Audience  | Human contributors and AI agents     |
| Authority | Repository maintainers               |


## 1. Purpose and application

These principles govern the evolution of `backend-api`, `sync-service`, and `mobile-app`. They establish decision criteria, not a mandate to rewrite existing code. Project-specific engineering standards define concrete conventions and implementation rules. Existing deviations must be recorded and addressed only within an authorized change scope.

The terms **must** and **must not** denote requirements; **should** denotes a default that may be departed from with a documented justification; **may** denotes an option. Significant architectural exceptions require maintainer approval and a recorded decision. No exception may waive applicable security, privacy, or contractual obligations.

## 2. Code quality and maintainability



### EP-001 — Simplicity First (KISS)

Prefer the simplest solution that correctly satisfies established requirements. Additional layers, abstractions, dependencies and complexity must have a demonstrated purpose.

### EP-002 — Readability Over Cleverness

Code should communicate intent, responsibilities, control flow and side effects clearly. Prefer meaningful names and explicit implementations over unnecessarily compressed or obscure constructs.

### EP-003 — Consistency Over Personal Preference

Follow approved project conventions. Equivalent responsibilities should use equivalent patterns unless a meaningful technical difference justifies a departure. Do not introduce competing conventions merely because a contributor or tool prefers them.

### EP-004 — Avoid Knowledge Duplication (DRY)

Business rules, policies and shared definitions should have one authoritative implementation within their ownership boundary. Similar-looking code is not necessarily duplicated knowledge. Prefer limited duplication to an abstraction that incorrectly couples independent responsibilities.

### EP-005 — Avoid Speculative Engineering (YAGNI)

Implement established requirements. Consider foreseeable evolution without building unused infrastructure, interfaces, configuration options or extension mechanisms for hypothetical needs.

## 3. Architecture and design



### EP-006 — Separation of Concerns

Components must have clearly defined responsibilities. Presentation, orchestration, domain logic, persistence, transport and infrastructure concerns must remain appropriately separated according to approved project boundaries.

### EP-007 — High Cohesion and Low Coupling

Keep related responsibilities together and minimize unnecessary dependencies between unrelated components. A change in one module should not require unrelated modules to change without a genuine dependency.

### EP-008 — SOLID Design

Apply the single responsibility, open/closed, Liskov substitution, interface segregation and dependency inversion principles where they improve object-oriented design. Do not introduce interfaces, inheritance or patterns mechanically.

### EP-009 — Explicit Architectural Boundaries

Projects, modules and layers must have defined ownership and permitted dependency directions. Do not introduce circular dependencies or unauthorized cross-layer access. Significant changes to boundaries require approval.

### EP-010 — Composition Over Inheritance

Prefer composition of focused components. Inheritance is appropriate where a genuine substitutable contract or shared execution lifecycle exists; avoid deep or artificial inheritance hierarchies.

## 4. Data, contracts and security



### EP-011 — Authoritative Data Ownership

Define the authoritative owner of each business concept, dataset and configuration, including ownership at different synchronization stages where applicable. Replicas, caches and synchronization metadata must not become accidental competing sources of truth.

### EP-012 — Contract Stability

Treat API routes, payloads, serialization, synchronization protocols, database schemas, stored procedures, configuration formats and installer/deployment interfaces as compatibility boundaries. Breaking changes must be intentional, approved, documented and accompanied by an appropriate compatibility or migration strategy.

### EP-013 — Security and Privacy by Design

Protect patient, clinic and financial information throughout development. Authentication, authorization, tenant isolation, least privilege, secret management and sensitive-data protection are fundamental. Do not weaken controls or expose sensitive data in diagnostics, tests or documentation.

### EP-014 — Data Integrity and Correctness

Correctness takes priority over convenience and premature optimization. Preserve business rules, relational integrity, transaction guarantees and synchronization invariants. Invalid or inconsistent states must not be silently accepted.

## 5. Reliability and operational quality



### EP-015 — Design for Failure

External services, databases and networks can fail. Define predictable failure behavior and apply timeouts, cancellation, retries, idempotency and recovery mechanisms where appropriate. Do not retry operations blindly or conceal failures.

### EP-016 — Observability by Design

Important operations must be diagnosable. Use appropriate logging, audit records, correlation identifiers, metrics and error reporting without exposing sensitive information. Preserve meaningful diagnostic context.

### EP-017 — Testability and Verification

Design important behavior to be independently verifiable. Support changes with relevant automated tests, build checks or documented manual verification where automation is impractical. Do not hide, bypass or misrepresent failures. Distinguish pre-existing failures from regressions and unverified behavior.

## 6. Engineering workflow and evolution



### EP-018 — Incremental and Controlled Change

Keep changes focused, reviewable and reversible where practical. Separate features, bug fixes, refactoring and dependency upgrades when combining them would impair review or verification. Refactoring must preserve observable behavior unless a behavioral change is explicitly authorized.

### EP-019 — Documentation as an Engineering Responsibility

Maintain documentation for architecture, contracts, important operational behavior and engineering conventions alongside code. Explain intent and rationale rather than restating implementation. Record significant decisions and keep affected documentation synchronized with authorized changes.

### EP-020 — Evidence-Based Engineering

Justify significant abstractions, architecture changes, dependencies and optimizations using established requirements or technical evidence. Understand existing implementations before replacing them. Popularity, personal preference and AI recommendations alone are not sufficient justification.

## 7. Decision priorities

When principles conflict, use the following default order:

1. Security and privacy.
2. Correctness and data integrity.
3. Contract compatibility.
4. Reliability.
5. Maintainability.
6. Simplicity.
7. Performance.
8. Extensibility.
9. Personal preference.

This is a trade-off guide, not permission to violate a lower-ranked requirement. Performance essential to correctness, safety or contractual obligations takes the corresponding higher priority. Escalate unresolved conflicts rather than silently choosing a policy.

## 8. Application across the ecosystem

Project-specific standards should translate these principles into concrete rules, including architecture, naming, code organization, testing, data access and tooling. Use existing approved patterns where appropriate; do not mandate new patterns solely for uniformity across technologies. Automated enforcement should reflect approved standards, with existing violations baselined when necessary.

The root [AGENTS.md](../../AGENTS.md) translates these principles into contributor-agent workflow requirements. Temporary maintenance restrictions are maintained separately from permanent principles.

## 9. Revision control

Maintainers approve substantive changes. Keep principle identifiers stable; document meaningful revisions and their rationale in version history or an architecture decision record.


| Version | Date       | Change                                |
| ------- | ---------- | ------------------------------------- |
| 1.0     | 2026-12-13 | Initial approved set of 20 principles |


