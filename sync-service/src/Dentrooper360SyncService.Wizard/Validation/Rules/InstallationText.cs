using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation.Rules;

internal static class InstallationText
{
    public const string RuntimeSqlUnverified = "The runtime SQL login could not be verified.";

    public static string WithoutSecrets(string message, params string[] secrets)
    {
        foreach (var secret in secrets)
        {
            if (secret.Length > 0 && message.Contains(secret, StringComparison.Ordinal))
            {
                return RuntimeSqlUnverified;
            }
        }

        if (message.Contains("PWD=", StringComparison.OrdinalIgnoreCase)
            || message.Contains("Password=", StringComparison.OrdinalIgnoreCase))
        {
            return RuntimeSqlUnverified;
        }

        return message;
    }
}
