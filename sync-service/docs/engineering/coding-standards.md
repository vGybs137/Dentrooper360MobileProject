# Synchronization Service C# Coding Standards

Status: Approved conventions — 2026-12-13  
Authority: EP-001–EP-020; SS-DEC-003–008, 012–015.  
Scope: Handwritten managed C# in `sync-service/`; generated code and protected packaging/SQL artifacts excluded.

Align with the approved backend C# conventions while preserving service-specific requirements. These standards govern new code and authorized alignment; they do not authorize unrelated rewrites.

| Element | Convention |
|---|---|
| Types, methods, properties, constants, events | PascalCase |
| Interfaces | I + PascalCase |
| Private instance fields | _camelCase |
| Parameters and locals | camelCase |
| Async methods | Async suffix for Task/ValueTask operations, except framework/protected contracts |
| Files | Primary type name; one public top-level type per file by default |
| Namespaces | File-scoped; align with project and folder ownership, subject to compatibility |
| Tests | *Tests and descriptive Method_Scenario or behavior-based names |

Four-space indentation, Allman braces, usings outside namespaces. Use meaningful names and explicit access modifiers; omit redundant modifiers where safe. Prefer explicit local types; use `var` where obvious or necessary. Remove only redundant imports and decorative comments that contain no useful information. Preserve generated, designer and resource-related files unless a safe authorized tool-based change is required.

Prefer primary constructors for simple dependency injection; traditional constructors are appropriate for overloads, chaining, validation and complex initialization. Private readonly fields are preferred when storing dependencies where they improve clarity; direct primary constructor parameter usage is acceptable when capture and semantics are clear. Do not mechanically convert constructors or alter capture, initialization, lifetime or metadata.

Seal eligible concrete implementations and test classes by default. Preserve inheritance, fixtures, test discovery, public compatibility and framework requirements. Use separate interface files by default; tightly coupled private/nested types and deliberate cohesive model groups may share a file. Do not split files only because the first type differs from the filename if the group is intentional.

Keep nullable reference types and implicit usings enabled. Do not suppress warnings, change DTO shape or alter defaults, equality, nullability, serialization attributes or mutability during cleanup. Preserve UTC instant conventions for sync state and local timestamps for operator logs. Preserve cancellation, resource disposal, exceptions, logging meaning, SQL commands, retry and transaction behavior.

Remove code only after checking compiled and repository-wide references, tests, reflection, DI, serialization, configuration, licensing, tooling, packaging and external consumers. Test-only code is not dead code. Preserve existing public and persistence-sensitive contracts. See [cleanup plan](../maintenance/cleanup-plan.md) for candidate-specific decisions.

EditorConfig expresses style preferences, not new build-breaking enforcement. Run existing verification safely and compare exact results against baseline; do not modify tests to hide regressions.

References: [Microsoft C# coding conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions), [DI guidelines](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection-guidelines), [library compatibility](https://learn.microsoft.com/en-us/dotnet/core/compatibility/library-change-rules).
