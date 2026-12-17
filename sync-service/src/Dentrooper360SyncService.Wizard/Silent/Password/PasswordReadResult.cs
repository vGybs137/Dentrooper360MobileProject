namespace Dentrooper360SyncService.Wizard.Silent.Password;

internal readonly record struct PasswordReadResult(bool Succeeded, string Password, string Message);
