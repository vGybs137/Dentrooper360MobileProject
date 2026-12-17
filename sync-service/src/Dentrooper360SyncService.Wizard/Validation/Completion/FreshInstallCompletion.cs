using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation.Completion;

internal readonly record struct FreshInstallCompletion(bool Succeeded, bool RemoveInstalledService, bool DropGeneratedLogin, string Message);
