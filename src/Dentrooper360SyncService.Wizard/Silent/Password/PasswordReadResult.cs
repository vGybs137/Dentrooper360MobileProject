namespace Dentrooper360SyncService.Wizard.Silent;

internal readonly record struct PasswordReadResult(bool Succeeded, string Password, string Message);
