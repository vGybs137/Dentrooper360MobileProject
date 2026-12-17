# Backend C# Coding Standards

Status: Approved conventions — 2026-12-13  
Scope: Handwritten backend C#; existing generated artifacts excluded.  
Authority: EP-001–EP-020, DEC-005, DEC-007, DEC-009, DEC-012.

These rules govern new code and authorized alignment. They do not authorize unrelated rewrites or fixes. Must denotes a requirement; should denotes a default with justified exceptions.

## 1. Naming and organization

| Element | Convention |
|---|---|
| Projects, namespaces, types, methods, properties, events, constants | PascalCase |
| Interfaces | I + PascalCase |
| Private instance fields | _camelCase |
| Parameters and locals | camelCase |
| Async methods | Async suffix for Task/ValueTask-returning methods, except framework/interface contracts and existing protected names |
| Files | Primary type name, one public top-level type per file by default |
| Namespaces | File-scoped, match project and folder structure for handwritten types |
| Tests | *Tests classes, descriptive Method_Scenario or behavior-based test names |

Use descriptive names, avoid redundant context (e.g. CoreFirstSyncContext, not CoreFirstSyncSyncContext), and keep related type naming coherent. Closely coupled nested/private helpers may share a file; do not split mechanically at the expense of readability. Preserve external names and established protocol names.

## 2. Formatting and readability

Four spaces, no tabs for C# indentation; braces on new lines for declarations and control blocks; one statement per line. Usings outside file-scoped namespaces; remove genuinely redundant imports only after compilation. Use explicit access modifiers where applicable; omit redundant public on ordinary interface members. Prefer meaningful names and clear flow over compressed expressions. Comments explain intent, constraints and non-obvious decisions; remove obsolete decorative banners only where no information is lost. Do not manually format generated migrations.

## 3. Types and construction

- Nullable reference types and implicit usings remain enabled. Do not suppress nullability diagnostics to hide errors.
- Prefer primary constructors for simple DI; follow the existing pattern of private readonly fields when storing injected dependencies. Traditional constructors are appropriate for complex initialization, validation or constructor chaining. Do not convert constructors when capture, initialization order or metadata could change.
- Use private dependency fields by default. Reduce existing public visibility only after consumer and reflection checks.
- Prefer explicit local types; `var` is appropriate when the type is evident or required (e.g. anonymous types). No wholesale type inference conversions.
- Seal concrete implementation classes by default when inheritance is not intended and compatibility is established. Preserve existing public contract extensibility and ORM/proxy requirements. `AuthSessionResponse` must remain unsealed while `LoginResponse` inherits from it. Do not alter record/class shape, required/init/set semantics, equality or defaults during cleanup.
- Prefer composition to inheritance; interfaces must provide meaningful boundaries, not exist for every class.

## 4. Runtime behavior

Preserve cancellation propagation, async semantics, error classification, exceptions, validation rules, log meaning, DI lifetimes and transactional behavior. Use UTC `DateTimeOffset` for existing instant conventions; do not change date/time semantics. Preserve serialized names, enum values and error codes verbatim. Never remove, reorder, rename or renumber persistence-sensitive enums during cleanup. No query optimization, new exception policy, retry redesign or error-code consolidation under structural cleanup.

## 5. Removal and generated code

Unused private/internal code or obsolete tooling templates may be removed only after reference, reflection, DI, serialization, configuration, generated-code and consumer checks as applicable. Public DTOs, public extensions and endpoints require explicit compatibility review/approval; retain LoginResponse, ApiMetaData and GET /api/sync. Keep migration artifacts unchanged. A passing compile alone is insufficient proof of non-use.

## 6. Verification

Follow repository CI and safe test procedures. Preserve test assertions and coverage; compare exact failed/skipped test identities, warnings and audit results against baseline. Do not run destructive SQL tests without confirming isolated resources. Do not suppress warnings, failures or security findings. EditorConfig expresses formatting/style preferences; enforcement changes that affect build acceptance require separate approval.

References: [Microsoft C# coding conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions), [library compatibility rules](https://learn.microsoft.com/en-us/dotnet/core/compatibility/library-change-rules), [C# enum specification](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/enums).
