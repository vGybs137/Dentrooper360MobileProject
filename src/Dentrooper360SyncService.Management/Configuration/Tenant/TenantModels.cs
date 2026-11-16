namespace Dentrooper360SyncService.Management.Configuration.Tenant;

public sealed class TenantIndexEntry
{
    public required string CustomerId { get; init; }

    public bool Enabled { get; init; } = true;

    public string? Directory { get; init; }

    public string? ProductId { get; init; }
}

public sealed class TenantConfig
{
    public string Server { get; init; } = "";

    public string Database { get; init; } = "";

    public string RuntimeSqlLogin { get; init; } = "";

    public string? ClinicApiUrl { get; init; }

    public string? ProductId { get; init; }

    public string? ClinicCustomerId { get; init; }
}

public sealed class ManagedTenant
{
    public required TenantIndexEntry Index { get; init; }

    public required TenantConfig Config { get; init; }

    public required string TenantDirectory { get; init; }

    public bool RuntimeSqlSecretPresent { get; init; }

    public bool ClinicApiSecretPresent { get; init; }

    /// <summary>
    /// True for the on-premise root layout. That customer is not an entry in tenants.json.
    /// </summary>
    public bool IsInstallationDefault { get; init; }
}

public sealed class TenantUpsertRequest
{
    public required string CustomerId { get; init; }

    public bool Enabled { get; init; } = true;

    public string? Directory { get; init; }

    public string Server { get; init; } = "";

    public string Database { get; init; } = "";

    public string RuntimeSqlLogin { get; init; } = "";

    public string? ClinicApiUrl { get; init; }

    public string? ProductId { get; init; }

    public string? ClinicCustomerId { get; init; }

    /// <summary>When null or whitespace on update, the existing secret is kept.</summary>
    public string? RuntimeSqlPassword { get; init; }

    /// <summary>When null or whitespace on update, the existing secret is kept.</summary>
    public string? ClinicApiKey { get; init; }
}

internal sealed class TenantIndexDto
{
    public List<TenantIndexEntryDto>? Tenants { get; set; }
}

internal sealed class TenantIndexEntryDto
{
    public string? CustomerId { get; set; }

    public bool? Enabled { get; set; }

    public string? Directory { get; set; }

    public string? ProductId { get; set; }
}

internal sealed class TenantConfigDto
{
    public string? Server { get; set; }

    public string? Database { get; set; }

    public string? RuntimeSqlLogin { get; set; }

    public string? ClinicApiUrl { get; set; }

    public string? ProductId { get; set; }

    public string? ClinicCustomerId { get; set; }
}
