namespace Clinic.Application.Security.Options;

public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    /// <summary>
    /// Optional server-side pepper. When set, passwords are HMAC-SHA256-peppered before Argon2id.
    /// Leave empty in Development if unused; set via secrets/Key Vault in production.
    /// </summary>
    public string? PasswordPepper { get; init; }
}
