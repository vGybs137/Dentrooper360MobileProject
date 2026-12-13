# Synchronization Service Project Structure

Status: Approved direction — 2026-12-13  
Authority: SS-DEC-001, 003, 004, 007, 012, 013, 014.

Retain the seven production projects and four existing test projects. The following is a target ownership guide, not a mandate to create empty folders or relocate protected resources. Inspect actual files and prepare a source-to-destination map before moving them.

```text
sync-service/
  src/
    Dentrooper360SyncService.Worker/
      Clinic/
        Auth/
        Contracts/        # Auth, FirstSync, PersonPhotos, Pull, Ack, Push as needed
      Configuration/
      Cryptography/
      Data/
      Licensing/
      Logging/
      Management/
      Sync/
        Common/
        Core/             # Ack, FirstSync, PersonPhotos, Pull, Push
      Tenant/
      Program.cs
      Worker.cs
    Dentrooper360SyncService.Sync/
      Concurrency/
      Engine/
      FirstSync/
      ManagementIpc/
      Orchestration/
      Registry/
      Scheduling/
      Status/
      Tenant/
    Dentrooper360SyncService.Management/  # existing administrative roles
    Dentrooper360SyncService.Manager/     # Forms, Pages, Theming, Workspace
    Dentrooper360SyncService.Wizard/
      Application/
      Connection/
      Maintenance/
      Provisioning/
      Silent/
      Validation/
      Presentation/       # Forms, Pages, Session where safe
      sql/                # protected package location/content
    Dentrooper360SyncService.Installer/
    Dentrooper360SyncService.Bundle/
  tests/                  # retain existing project names
```

## Namespace alignment

Worker handwritten namespaces should identify the Worker project and actual folders, e.g. `Dentrooper360SyncService.Worker.Sync.Core.Push` and `Dentrooper360SyncService.Worker.Clinic`. Preserve existing assembly name, executable name, root namespace property, resource identities and service identity. Keep top-level entry points and framework-required namespace exceptions where appropriate.

Wizard namespaces should follow folder ownership. A safe mapped reorganization may replace `Wizard/Form/Pages` with `Presentation/Pages`; do not assume every existing type belongs there. Review WinForms partials, designer/resources, bootstrapper entry points, global usings, reflection, tests and WiX references before changes. Preserve runtime-facing fully qualified names if required. Update global usings only as necessary for approved moves.

## Approved naming alignment

| Existing | Target |
|---|---|
| ClinicPullSyncEngine | ClinicSyncEngine |
| CoreFirstSyncSyncOrchestrator | CoreFirstSyncOrchestrator |
| ICoreFirstSyncSyncOrchestrator | ICoreFirstSyncOrchestrator |
| CoreFirstSyncSyncResult | CoreFirstSyncResult |
| IPersonPhotoSyncOrchestrator.Start and implementations | StartAsync |

Update references, tests and documentation; preserve runtime behavior, including whether the photo task is awaited. Check logging category strings, reflection, DI and any external CLR consumers. Preserve protected names or defer if compatibility cannot be demonstrated.

## Transport organization

Inventory HTTP DTOs under Worker Clinic and related folders; organize pure transport models in `Clinic/Contracts` with protocol-family subfolders as warranted. Keep internal execution state, SQL mappings, registries, handlers and orchestration in their owning modules. Do not move IPC or configuration DTOs merely because they are serialized. Preserve external wire shape and avoid backend project references or new assemblies.

## Other organization rules

Retain Manager/Management separation, Sync scheduler ownership, role-oriented Wizard folders and all installer/bundle/SQL packaging locations. Use one public type per file by default, allowing meaningful cohesive model groups. Preserve test project identities, InternalsVisibleTo declarations and discovery. Avoid moving operational artifacts for cosmetic consistency.
