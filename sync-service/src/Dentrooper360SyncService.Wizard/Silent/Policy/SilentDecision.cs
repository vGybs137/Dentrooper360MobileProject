namespace Dentrooper360SyncService.Wizard.Silent.Policy;

internal readonly record struct SilentDecision(bool Succeeded, SilentStep Step, bool PasswordFileRequired, string Message)
{
    public static SilentDecision Ok(SilentStep step, bool passwordFileRequired) => new(true, step, passwordFileRequired, "");

    public static SilentDecision Fail(string message) => new(false, SilentStep.None, false, message);
}
