using System.Text.Json;
using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Maintenance.Completion;

internal readonly record struct MaintenanceCompletion(bool Succeeded, bool DropLoginCreatedThisRun, bool RestorePreviousConfig, bool DeleteRuntimeFiles, string Message);
