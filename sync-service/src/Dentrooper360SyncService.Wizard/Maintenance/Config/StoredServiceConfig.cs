using System.Text.Json;
using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Maintenance.Config;

internal sealed class StoredServiceConfig
{
    public DeploymentMode DeploymentMode { get; init; }

    public string Server { get; init; } = "";

    public string Database { get; init; } = "";

    public string RuntimeSqlLogin { get; init; } = "";

    public int SchemaVersion { get; init; }

    public bool SecretPresent { get; init; }

    public bool IsValid { get; init; }

    public void ApplyTo(SetupRequest request)
    {
        request.DeploymentMode = DeploymentMode;
        request.SqlServer = Server;
        request.DatabaseName = Database;
        request.RuntimeSqlLogin = RuntimeSqlLogin;
    }

    public static StoredServiceConfig Read()
    {
        var secretPresent = File.Exists(Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin"));
        var configPath = Path.Combine(CoreSql.ConfigDirectory, "service-config.json");
        if (!File.Exists(configPath))
        {
            return Missing(secretPresent);
        }

        try
        {
            return Parse(File.ReadAllText(configPath), secretPresent);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return Missing(secretPresent);
        }
    }

    public static StoredServiceConfig Parse(string json, bool secretPresent)
    {
        try
        {
            var dto = JsonSerializer.Deserialize<StoredServiceConfigDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (dto is null
                || string.IsNullOrWhiteSpace(dto.Server)
                || string.IsNullOrWhiteSpace(dto.Database)
                || string.IsNullOrWhiteSpace(dto.RuntimeSqlLogin)
                || dto.DeploymentMode is not ("OnPremise" or "Cloud"))
            {
                return Missing(secretPresent);
            }

            return new StoredServiceConfig
            {
                DeploymentMode = dto.DeploymentMode == "Cloud" ? DeploymentMode.Cloud : DeploymentMode.OnPremise,
                Server = dto.Server,
                Database = dto.Database,
                RuntimeSqlLogin = dto.RuntimeSqlLogin,
                SchemaVersion = dto.SchemaVersion,
                SecretPresent = secretPresent,
                IsValid = true,
            };
        }
        catch (JsonException)
        {
            return Missing(secretPresent);
        }
    }

    private static StoredServiceConfig Missing(bool secretPresent) => new() { SecretPresent = secretPresent };

    private sealed class StoredServiceConfigDto
    {
        public string? DeploymentMode { get; set; }

        public string? Server { get; set; }

        public string? Database { get; set; }

        public string? RuntimeSqlLogin { get; set; }

        public int SchemaVersion { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("provisioningSchemaVersion")]
        public int ProvisioningSchemaVersion
        {
            get => SchemaVersion;
            set => SchemaVersion = value;
        }
    }
}
